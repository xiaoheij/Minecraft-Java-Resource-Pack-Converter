using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace MCResourcePackConverter
{
    public sealed class ConversionOptions
    {
        public string InputPath;
        public string OutputPath;
        public VersionInfo Target;
        public bool SmartLayout = true;
        public bool GenerateItemDefinitions = true;
        public bool SafeShaderFallback = true;
        public bool Overwrite;
    }

    public sealed class ConversionResult
    {
        public bool Success;
        public string Error;
        public string OutputPath;
        public int SourceFormat;
        public string SourceLabel;
        public VersionInfo SourceVersion;
        public VersionInfo Target;
        public string Description;
        public int TotalFiles;
        public int CopiedFiles;
        public int RenamedFiles;
        public int JsonFixed;
        public int GeneratedFiles;
        public int LanguageFiles;
        public int TextureFixed;
        public int ShaderFixed;
        public int ShaderFallback;
        public int SkippedFiles;
        public readonly List<string> Warnings = new List<string>();
        public readonly List<string> Details = new List<string>();

        public void AddWarning(string text)
        {
            if (String.IsNullOrEmpty(text)) return;
            for (int i = 0; i < Warnings.Count; i++)
            {
                if (String.Equals(Warnings[i], text, StringComparison.Ordinal))
                    return;
            }
            Warnings.Add(text);
        }

        public void AddDetail(string text)
        {
            if (!String.IsNullOrEmpty(text))
                Details.Add(text);
        }
    }

    public sealed class PackException : Exception
    {
        public PackException(string message) : base(message) { }
        public PackException(string message, Exception inner) : base(message, inner) { }
    }

    internal sealed class PackFile
    {
        public string Name;
        public long Length;
        public DateTime LastWriteTime;
        public ZipArchiveEntry ZipEntry;
        public string FullPath;
    }

    /// <summary>
    /// Opens either a .zip resource pack or an unpacked folder and produces a
    /// flat list of files relative to the pack root.
    /// </summary>
    internal sealed class PackInput : IDisposable
    {
        public string InputPath;
        public bool IsZip;
        public string RootPrefix = "";
        public string PackRoot;
        public readonly List<PackFile> Files = new List<PackFile>();
        public Dictionary<string, object> Metadata;
        public string MetadataText;
        private FileStream _zipStream;
        private ZipArchive _zip;

        private static readonly string[] NoiseNames = new string[]
        {
            ".DS_Store", "Thumbs.db", "desktop.ini"
        };

        public PackInput(string path)
        {
            if (String.IsNullOrWhiteSpace(path))
                throw new PackException("请选择材质包文件或文件夹。");
            InputPath = Path.GetFullPath(path);
            if (Directory.Exists(InputPath))
            {
                OpenFolder();
            }
            else if (File.Exists(InputPath))
            {
                if (!InputPath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                    throw new PackException("仅支持 .zip 材质包或未打包的文件夹。");
                OpenZip();
            }
            else
            {
                throw new PackException("找不到文件或文件夹：\n" + InputPath);
            }

            LoadMetadata();
        }

        private void OpenZip()
        {
            IsZip = true;
            try
            {
                _zipStream = new FileStream(InputPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                _zip = new ZipArchive(_zipStream, ZipArchiveMode.Read, false, Encoding.UTF8);

                // Some older Chinese packs store file names in GBK/CP936 without
                // the ZIP UTF-8 flag. UTF-8 decoding replaces those bytes with
                // U+FFFD, so reopen with the legacy code page when detected.
                if (HasReplacementCharacters(_zip))
                {
                    _zip.Dispose();
                    _zipStream.Dispose();
                    _zipStream = new FileStream(InputPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                    _zip = new ZipArchive(_zipStream, ZipArchiveMode.Read, false, LegacyZipEncoding());
                }
            }
            catch (Exception ex)
            {
                throw new PackException("无法读取 ZIP 文件，文件可能已损坏或被占用。", ex);
            }

            var all = new List<PackFile>();
            foreach (ZipArchiveEntry entry in _zip.Entries)
            {
                if (entry.FullName.EndsWith("/", StringComparison.Ordinal))
                    continue;
                string name = NormalizeEntryName(entry.FullName);
                if (name == null) continue;
                if (IsNoise(name)) continue;
                var file = new PackFile();
                file.Name = name;
                file.Length = entry.Length;
                try { file.LastWriteTime = entry.LastWriteTime.DateTime; }
                catch { file.LastWriteTime = DateTime.Now; }
                file.ZipEntry = entry;
                all.Add(file);
            }

            if (all.Count == 0)
                throw new PackException("ZIP 文件中没有可读取的文件。");

            string prefix = DetectZipRoot(all);
            RootPrefix = prefix;
            for (int i = 0; i < all.Count; i++)
            {
                if (prefix.Length > 0)
                {
                    if (!all[i].Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                        continue;
                    all[i].Name = all[i].Name.Substring(prefix.Length);
                }
                if (all[i].Name.Length == 0) continue;
                Files.Add(all[i]);
            }

            if (Files.Count == 0)
                throw new PackException("ZIP 包根目录下没有找到资源文件。");
        }

        private static bool HasReplacementCharacters(ZipArchive archive)
        {
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                if (entry.FullName.IndexOf('\uFFFD') >= 0)
                    return true;
            }
            return false;
        }

        private static Encoding LegacyZipEncoding()
        {
            try
            {
                return Encoding.GetEncoding(936);
            }
            catch
            {
                return Encoding.Default;
            }
        }

        private void OpenFolder()
        {
            IsZip = false;
            string root = InputPath;
            if (!File.Exists(Path.Combine(root, "pack.mcmeta")))
            {
                string[] children = Directory.GetDirectories(root);
                string found = null;
                for (int i = 0; i < children.Length; i++)
                {
                    if (File.Exists(Path.Combine(children[i], "pack.mcmeta")))
                    {
                        if (found != null)
                            throw new PackException("文件夹中有多个子文件夹包含 pack.mcmeta，无法确定材质包根目录。");
                        found = children[i];
                    }
                }
                if (found == null)
                    throw new PackException("没有找到 pack.mcmeta。请选择材质包根目录（pack.mcmeta 所在文件夹）。");
                root = found;
            }

            PackRoot = root;
            string[] files;
            try
            {
                files = Directory.GetFiles(root, "*", SearchOption.AllDirectories);
            }
            catch (Exception ex)
            {
                throw new PackException("无法遍历材质包文件夹：" + ex.Message, ex);
            }

            for (int i = 0; i < files.Length; i++)
            {
                string full = files[i];
                FileAttributes attr;
                try { attr = File.GetAttributes(full); }
                catch { continue; }
                if ((attr & FileAttributes.ReparsePoint) != 0) continue;
                string rel = full.Substring(root.Length).TrimStart('\\', '/').Replace('\\', '/');
                if (rel.Length == 0 || IsNoise(rel)) continue;
                var file = new PackFile();
                file.Name = rel;
                file.FullPath = full;
                try
                {
                    var info = new FileInfo(full);
                    file.Length = info.Length;
                    file.LastWriteTime = info.LastWriteTime;
                }
                catch
                {
                    file.Length = 0;
                    file.LastWriteTime = DateTime.Now;
                }
                Files.Add(file);
            }

            if (Files.Count == 0)
                throw new PackException("材质包文件夹是空的。");
        }

        private static string DetectZipRoot(List<PackFile> all)
        {
            for (int i = 0; i < all.Count; i++)
            {
                if (String.Equals(all[i].Name, "pack.mcmeta", StringComparison.OrdinalIgnoreCase))
                    return "";
            }

            var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < all.Count; i++)
            {
                string name = all[i].Name;
                int slash = name.IndexOf('/');
                if (slash <= 0) continue;
                string first = name.Substring(0, slash);
                if (String.Equals(first, "__MACOSX", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (name.EndsWith("/pack.mcmeta", StringComparison.OrdinalIgnoreCase))
                    roots.Add(first);
            }

            if (roots.Count == 1)
            {
                foreach (string root in roots)
                    return root + "/";
            }
            if (roots.Count > 1)
                throw new PackException("ZIP 中有多个文件夹包含 pack.mcmeta，无法确定材质包根目录。");
            return "";
        }

        private static string NormalizeEntryName(string name)
        {
            if (name == null) return null;
            name = name.Replace('\\', '/').TrimStart('/');
            if (name.Length == 0) return null;
            string[] parts = name.Split('/');
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == "..") return null;
            }
            return name;
        }

        private static bool IsNoise(string name)
        {
            string file = name.Replace('\\', '/');
            int slash = file.LastIndexOf('/');
            if (slash >= 0) file = file.Substring(slash + 1);
            for (int i = 0; i < NoiseNames.Length; i++)
            {
                if (String.Equals(file, NoiseNames[i], StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            if (file.StartsWith("._", StringComparison.Ordinal)) return true;
            return false;
        }

        private void LoadMetadata()
        {
            PackFile meta = Find("pack.mcmeta");
            if (meta == null)
                throw new PackException("材质包根目录缺少 pack.mcmeta。");
            MetadataText = ReadText(meta);
            try
            {
                Metadata = JsonUtil.ParseObject(MetadataText);
            }
            catch (Exception ex)
            {
                throw new PackException("pack.mcmeta 不是有效的 JSON：" + ex.Message, ex);
            }

            object packValue;
            if (!Metadata.TryGetValue("pack", out packValue) || !(packValue is Dictionary<string, object>))
                throw new PackException("pack.mcmeta 缺少有效的 pack 对象。");
        }

        public PackFile Find(string relativeName)
        {
            for (int i = 0; i < Files.Count; i++)
            {
                if (String.Equals(Files[i].Name, relativeName, StringComparison.OrdinalIgnoreCase))
                    return Files[i];
            }
            return null;
        }

        public bool Contains(string relativeName)
        {
            return Find(relativeName) != null;
        }

        public byte[] ReadAllBytes(PackFile file)
        {
            try
            {
                if (file.ZipEntry != null)
                {
                    using (Stream stream = file.ZipEntry.Open())
                    using (MemoryStream memory = new MemoryStream())
                    {
                        stream.CopyTo(memory);
                        return memory.ToArray();
                    }
                }
                return File.ReadAllBytes(file.FullPath);
            }
            catch (Exception ex)
            {
                throw new PackException("读取文件失败：" + file.Name + "\n" + ex.Message, ex);
            }
        }

        public string ReadText(PackFile file)
        {
            return DecodeText(ReadAllBytes(file));
        }

        public Stream OpenRead(PackFile file)
        {
            try
            {
                if (file.ZipEntry != null)
                    return file.ZipEntry.Open();
                return new FileStream(file.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            }
            catch (Exception ex)
            {
                throw new PackException("读取文件失败：" + file.Name + "\n" + ex.Message, ex);
            }
        }

        public static string DecodeText(byte[] bytes)
        {
            if (bytes == null) return "";
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
                return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
            try
            {
                return new UTF8Encoding(false, true).GetString(bytes);
            }
            catch
            {
                return Encoding.Default.GetString(bytes);
            }
        }

        public void Dispose()
        {
            if (_zip != null) _zip.Dispose();
            if (_zipStream != null) _zipStream.Dispose();
        }
    }

    /// <summary>
    /// Converts a pack by streaming files into a new zip. The source archive is
    /// never modified.
    /// </summary>
    public sealed class PackConverter
    {
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        public Action<int, string> Progress;
        public Func<bool> IsCancelled;

        public ConversionResult Convert(ConversionOptions options)
        {
            if (options == null) throw new ArgumentNullException("options");
            if (options.Target == null) throw new ArgumentException("未选择目标版本。");
            if (String.IsNullOrWhiteSpace(options.OutputPath))
                throw new ArgumentException("未指定输出文件。");

            var result = new ConversionResult();
            result.Target = options.Target;
            string output = Path.GetFullPath(options.OutputPath);
            result.OutputPath = output;

            if (String.Equals(Path.GetFullPath(options.InputPath), output, StringComparison.OrdinalIgnoreCase))
                throw new PackException("输出文件不能与输入材质包相同。请换一个文件名。");
            if (File.Exists(output) && !options.Overwrite)
                throw new PackException("输出文件已存在。请换一个文件名，或允许覆盖。");

            string directory = Path.GetDirectoryName(output);
            if (String.IsNullOrEmpty(directory) || !Directory.Exists(directory))
                throw new PackException("输出文件夹不存在：" + directory);

            string part = output + ".part";
            if (File.Exists(part))
            {
                try { File.Delete(part); }
                catch { }
            }

            PackInput input = null;
            try
            {
                Report(0, "正在读取材质包…");
                input = new PackInput(options.InputPath);
                for (int i = input.Files.Count - 1; i >= 0; i--)
                {
                    string full = input.Files[i].FullPath;
                    if (full == null) continue;
                    if (String.Equals(full, output, StringComparison.OrdinalIgnoreCase) ||
                        String.Equals(full, part, StringComparison.OrdinalIgnoreCase))
                        input.Files.RemoveAt(i);
                }
                result.Description = ReadDescription(input.Metadata);
                DetectSource(input, result);
                BuildWarnings(input, options, result);

                Context ctx = new Context();
                ctx.SourceFormat = result.SourceFormat;
                ctx.TargetFormat = options.Target.Format;
                ctx.SmartLayout = options.SmartLayout;
                ctx.GenerateItems = options.GenerateItemDefinitions && ctx.SourceFormat > 0 &&
                                    ctx.SourceFormat < 46 && ctx.TargetFormat >= 46;

                ctx.FlattenUp = options.SmartLayout && ctx.SourceFormat > 0 &&
                                ctx.SourceFormat < 4 && ctx.TargetFormat >= 4;
                ctx.SoundUpgrade = ctx.SourceFormat > 0 && ctx.SourceFormat < 4 &&
                                   ctx.TargetFormat >= 4;
                ctx.FlattenDown = options.SmartLayout && ctx.SourceFormat >= 4 &&
                                  ctx.TargetFormat < 4;
                ctx.GrassUp = options.SmartLayout && ctx.SourceFormat > 0 &&
                              ctx.SourceFormat < 22 && ctx.TargetFormat >= 22;
                ctx.GrassDown = options.SmartLayout && ctx.SourceFormat >= 22 &&
                                ctx.TargetFormat < 22;
                ctx.NeedsPathWork = ctx.FlattenUp || ctx.FlattenDown || ctx.GrassUp || ctx.GrassDown;
                ctx.NeedsJsonRewrite = ctx.NeedsPathWork;
                ctx.TintLegacyWater = ctx.FlattenDown && ctx.SourceFormat >= 4 && ctx.TargetFormat < 4;
                ctx.ShaderUpgrade = ctx.SourceFormat > 0 && ctx.SourceFormat < 97 &&
                                    ctx.TargetFormat >= 97;
                ctx.SafeShaderFallback = ctx.ShaderUpgrade && options.SafeShaderFallback;

                result.AddDetail("pack.mcmeta：" + SourceFormatLabel(result) + " → " +
                                 options.Target.MetadataLabel);
                if (ctx.FlattenUp)
                    result.AddDetail("应用 1.13 扁平化迁移（纹理、模型、方块状态、语言文件）。");
                if (ctx.GrassUp)
                    result.AddDetail("应用 1.20.3 的 grass → short_grass 重命名。");
                if (ctx.GenerateItems)
                    result.AddDetail("生成 1.21.4+ 的 items/ 物品模型定义。");
                if (ctx.SafeShaderFallback)
                    result.AddDetail("26.3 着色器安全模式：自定义核心着色器将回退为原版，避免重载失败。");
                else if (ctx.ShaderUpgrade)
                    result.AddDetail("升级 26.3 着色器语法（layout location、#include、核心着色器重命名）。");

                var sourcePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < input.Files.Count; i++)
                    sourcePaths.Add(input.Files[i].Name);

                var written = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var itemModels = new List<ItemModelCandidate>();
                bool needsTintedCross = ctx.FlattenDown && ctx.SourceFormat >= 4 &&
                    !sourcePaths.Contains("assets/minecraft/models/block/tinted_cross.json");

                if (ctx.ShaderUpgrade)
                {
                    for (int i = 0; i < input.Files.Count; i++)
                    {
                        PackFile shaderFile = input.Files[i];
                        if (String.Equals(shaderFile.Name, "assets/minecraft/shaders/core/rendertype_entity_translucent_cull.fsh", StringComparison.OrdinalIgnoreCase))
                            ctx.PortStarEntity = LegacyEffectShaders.IsStarEntity(input.ReadText(shaderFile));
                        else if (String.Equals(shaderFile.Name, "assets/minecraft/shaders/core/particle.fsh", StringComparison.OrdinalIgnoreCase))
                            ctx.PortStarParticle = LegacyEffectShaders.IsStarParticle(input.ReadText(shaderFile));
                    }
                    if (ctx.PortStarEntity && !sourcePaths.Contains("assets/minecraft/shaders/core/rendertype_entity_translucent_cull.vsh"))
                        ctx.PortStarEntity = false;
                    if (ctx.PortStarParticle && !sourcePaths.Contains("assets/minecraft/shaders/core/particle.vsh"))
                        ctx.PortStarParticle = false;
                }

                using (FileStream fs = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None))
                using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Create, false, Utf8NoBom))
                {
                    // pack.mcmeta is always regenerated.
                    byte[] metaBytes = BuildMetadata(input.Metadata, options.Target);
                    AddBytes(zip, "pack.mcmeta", metaBytes, DateTime.Now);
                    written.Add("pack.mcmeta");

                    int total = input.Files.Count;
                    int lastPercent = -1;
                    for (int index = 0; index < input.Files.Count; index++)
                    {
                        if (IsCancelled != null && IsCancelled())
                            throw new OperationCanceledException();

                        PackFile file = input.Files[index];
                        if (String.Equals(file.Name, "pack.mcmeta", StringComparison.OrdinalIgnoreCase))
                            continue;
                        result.TotalFiles++;

                        bool renamed;
                        string dest = TransformPath(file.Name, ctx, out renamed);
                        if (dest == null) continue;

                        if (String.Equals(dest, "pack.mcmeta", StringComparison.OrdinalIgnoreCase))
                            continue;

                        if ((ctx.PortStarEntity && IsLegacyStarEntityPath(dest)) ||
                            (ctx.PortStarParticle && IsLegacyStarParticlePath(dest)))
                        {
                            continue;
                        }
                        if (ctx.SafeShaderFallback && IsCoreShaderOverridePath(dest))
                        {
                            result.ShaderFallback++;
                            result.AddDetail("着色器安全模式：已禁用自定义核心着色器 " + file.Name);
                            continue;
                        }
                        if (ctx.ShaderUpgrade && IsRemovedLegacyShaderPath(dest))
                        {
                            result.ShaderFallback++;
                            result.AddDetail("已移除 26.3 不再使用的旧文字着色器：" + file.Name);
                            continue;
                        }
                        if (ctx.ShaderUpgrade && IsOitSensitiveShader(dest))
                        {
                            string oitSource = DecodeShaderText(input.ReadAllBytes(file));
                            if (oitSource.IndexOf("OIT_ALPHA_ONLY", StringComparison.OrdinalIgnoreCase) < 0 &&
                                oitSource.IndexOf("executeAlphaOnlyPhase", StringComparison.OrdinalIgnoreCase) < 0)
                            {
                                result.ShaderFallback++;
                                result.AddDetail("已回退 26.3 不兼容 OIT 着色器：" + file.Name + "（使用原版着色器）");
                                continue;
                            }
                        }

                        // .lang -> .json is a content conversion, handled below.
                        bool langUp = ctx.FlattenUp && IsLangPath(file.Name);
                        bool langDown = ctx.FlattenDown && IsLangJsonPath(file.Name);
                        if (langUp)
                        {
                            string langDest = LangJsonPath(file.Name);
                            if (sourcePaths.Contains(langDest) || written.Contains(langDest))
                            {
                                result.SkippedFiles++;
                                result.AddWarning("已跳过 " + file.Name + "：目标语言文件 " + langDest + " 已存在。");
                                continue;
                            }
                            byte[] langBytes = input.ReadAllBytes(file);
                            string json = ConvertLangToJson(langBytes, result, file.Name);
                            AddText(zip, langDest, json, file.LastWriteTime);
                            written.Add(langDest);
                            result.LanguageFiles++;
                            result.RenamedFiles++;
                            result.CopiedFiles++;
                            continue;
                        }
                        if (langDown)
                        {
                            string langDest = LangLegacyPath(file.Name);
                            if (sourcePaths.Contains(langDest) || written.Contains(langDest))
                            {
                                result.SkippedFiles++;
                                continue;
                            }
                            string jsonText = input.ReadText(file);
                            string lang = ConvertJsonToLang(jsonText, result, file.Name);
                            if (lang == null) continue;
                            AddText(zip, langDest, lang, file.LastWriteTime);
                            written.Add(langDest);
                            result.LanguageFiles++;
                            result.RenamedFiles++;
                            result.CopiedFiles++;
                            continue;
                        }

                        if (written.Contains(dest))
                        {
                            result.SkippedFiles++;
                            result.AddWarning("目标路径重复，已跳过：" + file.Name + " → " + dest);
                            continue;
                        }

                        bool needsSounds = ctx.SoundUpgrade &&
                            String.Equals(dest, "assets/minecraft/sounds.json", StringComparison.OrdinalIgnoreCase);
                        if (needsSounds)
                        {
                            string soundsText = input.ReadText(file);
                            bool soundsChanged;
                            string upgradedSounds = UpgradeLegacySoundsJson(soundsText, ctx, result, out soundsChanged);
                            if (soundsChanged)
                            {
                                AddText(zip, dest, upgradedSounds, file.LastWriteTime);
                                result.JsonFixed++;
                            }
                            else
                            {
                                AddFromSource(zip, dest, input, file);
                            }
                            written.Add(dest);
                            result.CopiedFiles++;
                            continue;
                        }

                        bool needsJson = ctx.NeedsJsonRewrite && IsModelJsonPath(dest);
                        bool needsItem = ctx.GenerateItems && IsItemModelPath(dest);
                        bool needsWater = ctx.TintLegacyWater && IsLegacyWaterTexture(dest);
                        bool needsShader = ctx.ShaderUpgrade && IsShaderTextPath(dest);
                        if (needsJson || needsItem || needsWater || needsShader)
                        {
                            byte[] content = input.ReadAllBytes(file);
                            bool changed;
                            byte[] transformed = TransformContent(file.Name, dest, content, ctx, result, out changed);
                            if (changed)
                                result.JsonFixed++;
                            if (needsWater)
                            {
                                bool tinted;
                                transformed = TintLegacyWater(transformed, dest, result, out tinted);
                                if (tinted) result.TextureFixed++;
                            }
                            if (needsShader)
                            {
                                string shaderText = DecodeShaderText(transformed);
                                bool shaderChanged;
                                string upgraded = UpgradeShaderFor263(shaderText, dest, out shaderChanged);
                                if (shaderChanged)
                                {
                                    transformed = Utf8NoBom.GetBytes(upgraded);
                                    result.ShaderFixed++;
                                }
                            }
                            if (needsItem)
                            {
                                ItemModelCandidate candidate = TryReadItemModel(dest, transformed, result);
                                if (candidate != null) itemModels.Add(candidate);
                            }
                            AddBytes(zip, dest, transformed, file.LastWriteTime);
                        }
                        else
                        {
                            AddFromSource(zip, dest, input, file);
                        }

                        if (renamed) result.RenamedFiles++;
                        written.Add(dest);
                        result.CopiedFiles++;

                        int percent = total <= 0 ? 40 : 10 + (int)(70.0 * (index + 1) / total);
                        if (percent != lastPercent)
                        {
                            lastPercent = percent;
                            Report(percent, "正在处理 " + (index + 1) + " / " + total + " 个文件…");
                        }
                    }

                    if (ctx.GenerateItems && itemModels.Count > 0)
                    {
                        Report(88, "正在生成 1.21.4+ 物品定义…");
                        for (int i = 0; i < itemModels.Count; i++)
                        {
                            ItemModelCandidate candidate = itemModels[i];
                            string itemPath;
                            Dictionary<string, object> itemDefinition = BuildItemDefinition(candidate, result, out itemPath);
                            if (itemDefinition == null) continue;
                            if (sourcePaths.Contains(itemPath) || written.Contains(itemPath))
                                continue;
                            string json = JsonUtil.Serialize(itemDefinition, true);
                            AddText(zip, itemPath, json, DateTime.Now);
                            written.Add(itemPath);
                            result.GeneratedFiles++;
                        }
                    }

                    if (ctx.PortStarEntity)
                    {
                        string[] paths = new string[]
                        {
                            "assets/minecraft/shaders/core/entity.vsh",
                            "assets/minecraft/shaders/core/entity.fsh"
                        };
                        string[] texts = new string[]
                        {
                            LegacyEffectShaders.EntityVertex,
                            LegacyEffectShaders.EntityFragment
                        };
                        for (int i = 0; i < paths.Length; i++)
                        {
                            if (written.Contains(paths[i])) continue;
                            AddText(zip, paths[i], texts[i], DateTime.Now);
                            written.Add(paths[i]);
                            result.ShaderFixed++;
                        }
                        result.AddDetail("已移植 1.20.1 自定义实体着色器 → 26.3 entity（保留星空剑特效）。");
                        if (!sourcePaths.Contains("assets/minecraft/shaders/core/item.vsh") &&
                            !sourcePaths.Contains("assets/minecraft/shaders/core/item.fsh"))
                        {
                            AddText(zip, "assets/minecraft/shaders/core/item.vsh", LegacyEffectShaders.ItemVertex, DateTime.Now);
                            AddText(zip, "assets/minecraft/shaders/core/item.fsh", LegacyEffectShaders.ItemFragment, DateTime.Now);
                            written.Add("assets/minecraft/shaders/core/item.vsh");
                            written.Add("assets/minecraft/shaders/core/item.fsh");
                            result.ShaderFixed += 2;
                            result.AddDetail("已同步移植到 26.3 item 着色器（第一人称/手持剑特效）。");
                        }
                    }
                    if (ctx.PortStarParticle)
                    {
                        string[] paths = new string[]
                        {
                            "assets/minecraft/shaders/core/particle.vsh",
                            "assets/minecraft/shaders/core/particle.fsh"
                        };
                        string[] texts = new string[]
                        {
                            LegacyEffectShaders.ParticleVertex,
                            LegacyEffectShaders.ParticleFragment
                        };
                        for (int i = 0; i < paths.Length; i++)
                        {
                            AddText(zip, paths[i], texts[i], DateTime.Now);
                            written.Add(paths[i]);
                            result.ShaderFixed++;
                        }
                        result.AddDetail("已移植 1.20.1 自定义粒子着色器 → 26.3 particle（保留阿尔法标记特效）。");
                    }

                    if (needsTintedCross && !written.Contains("assets/minecraft/models/block/tinted_cross.json"))
                    {
                        AddText(zip, "assets/minecraft/models/block/tinted_cross.json", Legacy18TintedCross, DateTime.Now);
                        written.Add("assets/minecraft/models/block/tinted_cross.json");
                        result.GeneratedFiles++;
                        result.AddDetail("已生成 1.8 着色植物模型：models/block/tinted_cross.json");
                    }

                    Report(94, "正在完成 ZIP…");
                }

                if (File.Exists(output))
                {
                    try
                    {
                        File.Replace(part, output, null);
                    }
                    catch (PlatformNotSupportedException)
                    {
                        File.Delete(output);
                        File.Move(part, output);
                    }
                    catch (IOException)
                    {
                        File.Delete(output);
                        File.Move(part, output);
                    }
                    catch (UnauthorizedAccessException)
                    {
                        File.Delete(output);
                        File.Move(part, output);
                    }
                }
                else
                {
                    File.Move(part, output);
                }
                result.Success = true;
                result.OutputPath = output;
                result.AddDetail("输出：" + output);
                Report(100, "转换完成");
                return result;
            }
            catch (OperationCanceledException)
            {
                TryDelete(part);
                var cancelled = new ConversionResult();
                cancelled.Target = options.Target;
                cancelled.Error = "转换已取消。";
                return cancelled;
            }
            catch (PackException ex)
            {
                TryDelete(part);
                result.Error = ex.Message;
                return result;
            }
            catch (Exception ex)
            {
                TryDelete(part);
                result.Error = "转换失败：" + ex.Message;
                return result;
            }
            finally
            {
                if (input != null) input.Dispose();
            }
        }

        private sealed class Context
        {
            public int SourceFormat;
            public int TargetFormat;
            public bool SmartLayout;
            public bool GenerateItems;
            public bool FlattenUp;
            public bool FlattenDown;
            public bool GrassUp;
            public bool GrassDown;
            public bool NeedsPathWork;
            public bool NeedsJsonRewrite;
            public bool TintLegacyWater;
            public bool ShaderUpgrade;
            public bool SoundUpgrade;
            public bool SafeShaderFallback;
            public bool PortStarEntity;
            public bool PortStarParticle;
        }

        private sealed class ItemModelCandidate
        {
            public string Namespace;
            public string RelativePath;
            public string OutputPath;
            public Dictionary<string, object> Model;
        }

        private static void Report(Action<int, string> progress, int percent, string message)
        {
            if (progress != null) progress(percent, message);
        }

        private void Report(int percent, string message)
        {
            if (Progress != null) Progress(percent, message);
        }

        private static string SourceFormatLabel(ConversionResult result)
        {
            if (result.SourceVersion != null)
                return result.SourceVersion.Display + "（format " + result.SourceFormat + "）";
            if (result.SourceFormat > 0)
                return "未知版本（format " + result.SourceFormat + "）";
            return "未声明格式";
        }

        private static void DetectSource(PackInput input, ConversionResult result)
        {
            int format = GetPackFormat(input.Metadata);
            result.SourceFormat = format;
            result.SourceVersion = VersionCatalog.FindByFormat(format);
            result.SourceLabel = SourceFormatLabel(result);
            if (format <= 0)
                result.AddWarning("无法识别源 pack_format；将只更新元数据，不移动文件。");
            else if (result.SourceVersion == null)
                result.AddWarning("源格式 " + format + " 不在已知版本表中；只应用通用的路径规则。");
        }

        internal static int GetPackFormat(Dictionary<string, object> metadata)
        {
            if (metadata == null) return 0;
            object packValue;
            if (!metadata.TryGetValue("pack", out packValue)) return 0;
            Dictionary<string, object> pack = packValue as Dictionary<string, object>;
            if (pack == null) return 0;
            int format = 0;
            object min;
            if (pack.TryGetValue("min_format", out min))
            {
                format = JsonUtil.GetFormatMajor(min, 0);
            }
            else
            {
                object packFormat;
                if (pack.TryGetValue("pack_format", out packFormat))
                    format = JsonUtil.GetFormatMajor(packFormat, 0);
                else
                {
                    object supported;
                    if (pack.TryGetValue("supported_formats", out supported))
                        format = ReadSupportedFormat(supported);
                }
            }
            return format;
        }

        private static int ReadSupportedFormat(object value)
        {
            object[] array = value as object[];
            if (array != null && array.Length > 0)
                return JsonUtil.GetFormatMajor(array[array.Length - 1], 0);
            Dictionary<string, object> obj = value as Dictionary<string, object>;
            if (obj != null)
            {
                object max;
                if (obj.TryGetValue("max_inclusive", out max))
                    return JsonUtil.GetFormatMajor(max, 0);
                object min;
                if (obj.TryGetValue("min_inclusive", out min))
                    return JsonUtil.GetFormatMajor(min, 0);
            }
            return JsonUtil.GetFormatMajor(value, 0);
        }

        internal static string ReadDescription(Dictionary<string, object> metadata)
        {
            object packValue;
            if (metadata == null || !metadata.TryGetValue("pack", out packValue)) return "";
            Dictionary<string, object> pack = packValue as Dictionary<string, object>;
            if (pack == null) return "";
            object desc;
            if (!pack.TryGetValue("description", out desc) || desc == null) return "";
            string s = desc as string;
            if (s != null) return s;
            Dictionary<string, object> obj = desc as Dictionary<string, object>;
            if (obj != null)
            {
                object text;
                if (obj.TryGetValue("text", out text) && text is string) return (string)text;
            }
            return "自定义描述";
        }

        private static void BuildWarnings(PackInput input, ConversionOptions options, ConversionResult result)
        {
            int source = result.SourceFormat;
            int target = options.Target.Format;
            if (source > 0 && target < 4 && source >= 4)
            {
                result.AddWarning("降级到 1.12.2 及更早版本：1.13+ 的方块状态、模型和语言格式无法完全还原，建议只把此包当作素材来源。");
            }
            if (source > 0 && source < 18 && target >= 18)
            {
                if (input.Contains("assets/minecraft/textures/gui/icons.png") ||
                    input.Contains("assets/minecraft/textures/gui/widgets.png") ||
                    input.Contains("assets/minecraft/textures/gui/bars.png"))
                {
                    result.AddWarning("检测到旧版 GUI 图集（icons/widgets/bars.png）。1.20.2+ 已改为 gui/sprites/ 单图，本工具不会自动切图。");
                }
            }
            if (source > 0 && source < 46 && target >= 46)
            {
                result.AddWarning("1.21.4+ 使用 items/ 物品定义；已尽可能从 models/item 生成，但复杂的 overrides、CIT 和自定义渲染不会完全等价。");
            }
            if (source >= 46 && target > 0 && target < 46)
            {
                result.AddWarning("从 1.21.4+ 降级：items/ 物品定义无法还原成旧版 overrides，相关自定义物品可能失效。");
            }
            if (source > 0 && source < 4 && target >= 4)
            {
                if (HasPath(input, "/blockstates/"))
                    result.AddWarning("1.13 方块状态的属性名和值未自动重写；仅重命名了文件并修正了模型引用，请手动检查 variants。");
            }
            if (HasPath(input, "/optifine/") || HasPath(input, "/mcpatcher/") || HasPath(input, "/cit/"))
                result.AddWarning("检测到 OptiFine / MCPatcher / CIT 资源；这些格式不属于原版，未做转换。");
            if (HasPath(input, "/shaders/"))
                result.AddWarning("检测到着色器文件；不同版本的 shader 接口可能不兼容，未做转换。");
            if (target >= 69)
                result.AddWarning("目标为 1.21.9+：已写入 min_format/max_format；26.3 着色器语法已自动升级，无法自动迁移的着色器会回退原版，仍需进游戏检查字体与渲染。");
        }

        private static bool HasPath(PackInput input, string fragment)
        {
            for (int i = 0; i < input.Files.Count; i++)
            {
                if (input.Files[i].Name.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        private static byte[] BuildMetadata(Dictionary<string, object> original, VersionInfo target)
        {
            Dictionary<string, object> root = JsonUtil.ParseObject(JsonUtil.Serialize(original, false));
            object packValue;
            Dictionary<string, object> pack;
            if (!root.TryGetValue("pack", out packValue) || !(packValue is Dictionary<string, object>))
            {
                pack = new Dictionary<string, object>(StringComparer.Ordinal);
                root["pack"] = pack;
            }
            else
            {
                pack = (Dictionary<string, object>)packValue;
            }

            if (!pack.ContainsKey("description") || pack["description"] == null)
                pack["description"] = "Converted with MC Resource Pack Converter";

            pack.Remove("supported_formats");
            if (target.UsesMinMax)
            {
                pack.Remove("pack_format");
                pack["min_format"] = JsonUtil.IntPair(target.Format, target.Minor);
                pack["max_format"] = target.Minor > 0
                    ? (object)JsonUtil.IntPair(target.Format, target.Minor)
                    : (object)target.Format;
            }
            else
            {
                pack.Remove("min_format");
                pack.Remove("max_format");
                pack["pack_format"] = target.Format;
            }

            return Utf8NoBom.GetBytes(JsonUtil.Serialize(root, true));
        }

        private static string TransformPath(string path, Context ctx, out bool renamed)
        {
            renamed = false;
            string result = path.Replace('\\', '/');
            if (ctx.ShaderUpgrade) result = RenameShaderPath(result, ref renamed);
            if (!ctx.NeedsPathWork) return result;

            // Downwards: rename short_grass first, then undo folder flattening.
            if (ctx.GrassDown)
                result = RenameGrassPath(result, "short_grass", "grass", ref renamed);

            if (ctx.FlattenDown)
                result = UnflattenPath(result, ref renamed);

            // Upwards: flatten folders first, then apply the 1.20.3 rename.
            if (ctx.FlattenUp)
                result = FlattenPath(result, ref renamed);

            if (ctx.GrassUp)
                result = RenameGrassPath(result, "grass", "short_grass", ref renamed);

            return result;
        }

        private static string FlattenPath(string path, ref bool renamed)
        {
            string ns;
            string rest;
            if (!SplitAssets(path, out ns, out rest)) return path;

            string prefix = "assets/" + ns + "/";
            bool minecraft = String.Equals(ns, "minecraft", StringComparison.OrdinalIgnoreCase);

            if (rest.StartsWith("textures/blocks/", StringComparison.OrdinalIgnoreCase))
            {
                string rel = rest.Substring("textures/blocks/".Length);
                rel = MapTextureRel(rel, minecraft ? LegacyMappings.BlockTextureRenames : null);
                renamed = true;
                return prefix + "textures/block/" + rel;
            }
            if (rest.StartsWith("textures/items/", StringComparison.OrdinalIgnoreCase))
            {
                string rel = rest.Substring("textures/items/".Length);
                rel = MapTextureRel(rel, minecraft ? LegacyMappings.ItemTextureRenames : null);
                renamed = true;
                return prefix + "textures/item/" + rel;
            }
            if (rest.StartsWith("textures/entity/", StringComparison.OrdinalIgnoreCase) && minecraft)
            {
                string rel = rest.Substring("textures/entity/".Length);
                string baseName = StripKnownTextureExtension(rel);
                string ext = rel.Substring(baseName.Length);
                string mapped = MapFullRel(LegacyMappings.EntityTextureRenames, baseName);
                if (mapped != null)
                {
                    renamed = true;
                    return prefix + "textures/entity/" + mapped + ext;
                }
            }
            if (rest.StartsWith("models/block/", StringComparison.OrdinalIgnoreCase) && minecraft)
            {
                string rel = rest.Substring("models/block/".Length);
                if (String.Equals(rel, "grass_normal.json", StringComparison.OrdinalIgnoreCase))
                {
                    renamed = true;
                    return prefix + "models/block/grass_block.json";
                }
                string mapped = MapJsonRel(rel, LegacyMappings.BlockModelRenames);
                if (mapped != null)
                {
                    renamed = true;
                    return prefix + "models/block/" + mapped;
                }
            }
            if (rest.StartsWith("models/item/", StringComparison.OrdinalIgnoreCase) && minecraft)
            {
                string rel = rest.Substring("models/item/".Length);
                string mapped = MapJsonRel(rel, LegacyMappings.ItemModelRenames);
                if (mapped == null)
                    mapped = MapJsonRel(rel, LegacyMappings.ItemTextureRenames);
                if (mapped != null)
                {
                    renamed = true;
                    return prefix + "models/item/" + mapped;
                }
            }
            if (rest.StartsWith("blockstates/", StringComparison.OrdinalIgnoreCase) && minecraft)
            {
                string rel = rest.Substring("blockstates/".Length);
                string mapped = MapJsonRel(rel, LegacyMappings.BlockstateRenames);
                if (mapped != null)
                {
                    renamed = true;
                    return prefix + "blockstates/" + mapped;
                }
            }
            if (rest.StartsWith("lang/", StringComparison.OrdinalIgnoreCase) &&
                rest.EndsWith(".lang", StringComparison.OrdinalIgnoreCase))
            {
                string rel = rest.Substring("lang/".Length);
                string locale = rel.Substring(0, rel.Length - 5);
                renamed = true;
                return prefix + "lang/" + locale.ToLowerInvariant() + ".json";
            }
            return path;
        }

        private static string UnflattenPath(string path, ref bool renamed)
        {
            string ns;
            string rest;
            if (!SplitAssets(path, out ns, out rest)) return path;

            string prefix = "assets/" + ns + "/";
            bool minecraft = String.Equals(ns, "minecraft", StringComparison.OrdinalIgnoreCase);

            if (rest.StartsWith("textures/block/", StringComparison.OrdinalIgnoreCase))
            {
                string rel = rest.Substring("textures/block/".Length);
                rel = ReverseTextureRel(rel, minecraft ? LegacyMappings.BlockTextureRenames : null);
                renamed = true;
                return prefix + "textures/blocks/" + rel;
            }
            if (rest.StartsWith("textures/item/", StringComparison.OrdinalIgnoreCase))
            {
                string rel = rest.Substring("textures/item/".Length);
                rel = ReverseTextureRel(rel, minecraft ? LegacyMappings.ItemTextureRenames : null);
                renamed = true;
                return prefix + "textures/items/" + rel;
            }
            if (rest.StartsWith("textures/entity/", StringComparison.OrdinalIgnoreCase) && minecraft)
            {
                string rel = rest.Substring("textures/entity/".Length);
                string baseName = StripKnownTextureExtension(rel);
                string ext = rel.Substring(baseName.Length);
                string mapped = ReverseFullRel(LegacyMappings.EntityTextureRenames, baseName);
                if (mapped != null)
                {
                    renamed = true;
                    return prefix + "textures/entity/" + mapped + ext;
                }
            }
            if (rest.StartsWith("models/block/", StringComparison.OrdinalIgnoreCase) && minecraft)
            {
                string rel = rest.Substring("models/block/".Length);
                if (String.Equals(rel, "grass_block.json", StringComparison.OrdinalIgnoreCase))
                {
                    renamed = true;
                    return prefix + "models/block/grass_normal.json";
                }
                if (String.Equals(rel, "grass.json", StringComparison.OrdinalIgnoreCase))
                {
                    renamed = true;
                    return prefix + "models/block/tallgrass.json";
                }
                string mapped = ReverseJsonRel(rel, LegacyMappings.BlockModelRenames);
                if (mapped != null)
                {
                    renamed = true;
                    return prefix + "models/block/" + mapped;
                }
            }
            if (rest.StartsWith("models/item/", StringComparison.OrdinalIgnoreCase) && minecraft)
            {
                string rel = rest.Substring("models/item/".Length);
                string mapped = ReverseJsonRel(rel, LegacyMappings.ItemModelRenames);
                if (mapped == null)
                    mapped = ReverseJsonRel(rel, LegacyMappings.ItemTextureRenames);
                if (mapped != null)
                {
                    renamed = true;
                    return prefix + "models/item/" + mapped;
                }
            }
            if (rest.StartsWith("blockstates/", StringComparison.OrdinalIgnoreCase) && minecraft)
            {
                string rel = rest.Substring("blockstates/".Length);
                if (String.Equals(rel, "grass.json", StringComparison.OrdinalIgnoreCase))
                {
                    renamed = true;
                    return prefix + "blockstates/tallgrass.json";
                }
                string mapped = ReverseJsonRel(rel, LegacyMappings.BlockstateRenames);
                if (mapped != null)
                {
                    renamed = true;
                    return prefix + "blockstates/" + mapped;
                }
            }
            if (rest.StartsWith("lang/", StringComparison.OrdinalIgnoreCase) &&
                rest.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                string rel = rest.Substring("lang/".Length);
                string locale = rel.Substring(0, rel.Length - 5);
                renamed = true;
                return prefix + "lang/" + LocaleToLegacy(locale) + ".lang";
            }
            return path;
        }

        private static string RenameGrassPath(string path, string oldName, string newName, ref bool renamed)
        {
            string ns;
            string rest;
            if (!SplitAssets(path, out ns, out rest)) return path;
            if (!String.Equals(ns, "minecraft", StringComparison.OrdinalIgnoreCase)) return path;

            string prefix = "assets/" + ns + "/";
            string[] folders = new string[]
            {
                "textures/block/", "models/block/", "blockstates/"
            };
            for (int i = 0; i < folders.Length; i++)
            {
                if (!rest.StartsWith(folders[i], StringComparison.OrdinalIgnoreCase)) continue;
                string rel = rest.Substring(folders[i].Length);
                string baseName = StripKnownTextureExtension(rel);
                string ext = rel.Substring(baseName.Length);
                if (String.Equals(baseName, oldName, StringComparison.Ordinal))
                {
                    renamed = true;
                    return prefix + folders[i] + newName + ext;
                }
                return path;
            }
            return path;
        }

        private static byte[] TransformContent(string sourcePath, string destPath, byte[] content,
            Context ctx, ConversionResult result, out bool changed)
        {
            changed = false;
            if (!IsModelJsonPath(destPath)) return content;

            bool needsRewrite = ctx.FlattenUp || ctx.FlattenDown || ctx.GrassUp || ctx.GrassDown;
            if (!needsRewrite) return content;

            string text = PackInput.DecodeText(content);
            try
            {
                object root = JsonUtil.Parse(text);
                bool didChange;
                bool blockstate = IsBlockstateJsonPath(destPath);
                object updated = RewriteJson(root, ctx, "", false, blockstate, out didChange);
                if (!didChange) return content;
                changed = true;
                return Utf8NoBom.GetBytes(JsonUtil.Serialize(updated, true));
            }
            catch (Exception ex)
            {
                result.AddWarning("无法解析 JSON，已原样复制：" + sourcePath + "（" + ex.Message + "）");
                return content;
            }
        }

        private static bool IsModelJsonPath(string path)
        {
            if (!path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) return false;
            string ns;
            string rest;
            if (!SplitAssets(path, out ns, out rest)) return false;
            return rest.StartsWith("models/", StringComparison.OrdinalIgnoreCase) ||
                   rest.StartsWith("blockstates/", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsBlockstateJsonPath(string path)
        {
            if (!path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) return false;
            string ns;
            string rest;
            if (!SplitAssets(path, out ns, out rest)) return false;
            return rest.StartsWith("blockstates/", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsItemModelPath(string path)
        {
            string ns;
            string rest;
            if (!SplitAssets(path, out ns, out rest)) return false;
            return rest.StartsWith("models/item/", StringComparison.OrdinalIgnoreCase) &&
                   path.EndsWith(".json", StringComparison.OrdinalIgnoreCase);
        }

        private static object RewriteJson(object value, Context ctx, string key, bool inTextures,
            bool blockstate, out bool changed)
        {
            changed = false;
            string s = value as string;
            if (s != null)
            {
                string rewritten = s;
                if (String.Equals(key, "model", StringComparison.OrdinalIgnoreCase) && blockstate)
                {
                    rewritten = RewriteBlockstateModelReference(s, ctx);
                }
                else if (String.Equals(key, "parent", StringComparison.OrdinalIgnoreCase) ||
                    String.Equals(key, "model", StringComparison.OrdinalIgnoreCase))
                {
                    rewritten = RewriteModelReference(s, ctx);
                }
                else if (inTextures)
                {
                    rewritten = RewriteTextureReference(s, ctx);
                }
                if (!String.Equals(s, rewritten, StringComparison.Ordinal))
                {
                    changed = true;
                    return rewritten;
                }
                return s;
            }

            object[] array = value as object[];
            if (array != null)
            {
                for (int i = 0; i < array.Length; i++)
                {
                    bool childChanged;
                    array[i] = RewriteJson(array[i], ctx, key, inTextures, blockstate, out childChanged);
                    changed |= childChanged;
                }
                return array;
            }

            Dictionary<string, object> obj = value as Dictionary<string, object>;
            if (obj != null)
            {
                var keys = new List<string>(obj.Keys);
                for (int i = 0; i < keys.Count; i++)
                {
                    bool childChanged;
                    bool childTextures = inTextures ||
                        String.Equals(keys[i], "textures", StringComparison.OrdinalIgnoreCase);
                    obj[keys[i]] = RewriteJson(obj[keys[i]], ctx, keys[i], childTextures, blockstate, out childChanged);
                    changed |= childChanged;
                }
                return obj;
            }
            return value;
        }

        private static void SplitNamespace(string value, out string namespacePrefix, out string rest)
        {
            namespacePrefix = "";
            rest = value;
            int colon = value.IndexOf(':');
            if (colon > 0 && colon < value.Length - 1)
            {
                namespacePrefix = value.Substring(0, colon + 1);
                rest = value.Substring(colon + 1);
            }
        }

        private static string RewriteModelReference(string value, Context ctx)
        {
            if (String.IsNullOrEmpty(value)) return value;
            string ns;
            string rest;
            SplitNamespace(value, out ns, out rest);
            bool minecraft = ns.Length == 0 ||
                             String.Equals(ns, "minecraft:", StringComparison.OrdinalIgnoreCase);
            bool changed = false;

            if (ctx.GrassDown && minecraft &&
                String.Equals(rest, "block/short_grass", StringComparison.OrdinalIgnoreCase))
            {
                rest = "block/grass";
                changed = true;
            }

            if (ctx.FlattenDown)
            {
                if (String.Equals(rest, "block/grass_block", StringComparison.OrdinalIgnoreCase))
                {
                    rest = "block/grass_normal";
                    changed = true;
                }
                else if (rest.StartsWith("block/", StringComparison.OrdinalIgnoreCase) &&
                    !rest.StartsWith("blocks/", StringComparison.OrdinalIgnoreCase))
                {
                    string rel = rest.Substring(6);
                    if (minecraft) rel = ReverseModelRel(rel);
                    rest = "block/" + rel;
                    changed = true;
                }
                // Item model paths stay item/... in 1.8; only item textures
                // moved to textures/items.
            }

            if (ctx.FlattenUp)
            {
                if (rest.StartsWith("blocks/", StringComparison.OrdinalIgnoreCase))
                {
                    string rel = rest.Substring(7);
                    if (minecraft) rel = MapModelRel(rel, LegacyMappings.BlockModelRenames);
                    rest = "block/" + rel;
                    changed = true;
                }
                else if (rest.StartsWith("items/", StringComparison.OrdinalIgnoreCase))
                {
                    string rel = rest.Substring(6);
                    if (minecraft) rel = MapModelRel(rel, LegacyMappings.ItemModelRenames);
                    rest = "item/" + rel;
                    changed = true;
                }
                else if (minecraft && String.Equals(rest, "block/grass_normal", StringComparison.OrdinalIgnoreCase))
                {
                    rest = "block/grass_block";
                    changed = true;
                }
                else if (minecraft && rest.StartsWith("block/", StringComparison.OrdinalIgnoreCase))
                {
                    string rel = MapModelRel(rest.Substring(6), LegacyMappings.BlockModelRenames);
                    rest = "block/" + rel;
                    changed = true;
                }
                else if (minecraft && rest.StartsWith("item/", StringComparison.OrdinalIgnoreCase))
                {
                    string rel = MapItemModelRel(rest.Substring(5));
                    rest = "item/" + rel;
                    changed = true;
                }
            }

            if (ctx.GrassUp && minecraft &&
                String.Equals(rest, "block/grass", StringComparison.OrdinalIgnoreCase))
            {
                rest = "block/short_grass";
                changed = true;
            }

            return changed ? ns + rest : value;
        }

        private static string RewriteBlockstateModelReference(string value, Context ctx)
        {
            if (String.IsNullOrEmpty(value)) return value;
            string ns;
            string rest;
            SplitNamespace(value, out ns, out rest);
            bool minecraft = ns.Length == 0 ||
                             String.Equals(ns, "minecraft:", StringComparison.OrdinalIgnoreCase);
            bool changed = false;

            if (ctx.FlattenDown)
            {
                if (rest.StartsWith("block/", StringComparison.OrdinalIgnoreCase) &&
                    !rest.StartsWith("blocks/", StringComparison.OrdinalIgnoreCase))
                {
                    string rel = rest.Substring(6);
                    if (minecraft) rel = ReverseModelRel(rel);
                    rest = rel;
                    changed = true;
                }
                else if (rest.StartsWith("blocks/", StringComparison.OrdinalIgnoreCase))
                {
                    string rel = rest.Substring(7);
                    if (minecraft) rel = ReverseModelRel(rel);
                    rest = rel;
                    changed = true;
                }
            }
            else if (ctx.FlattenUp)
            {
                if (rest.StartsWith("block/", StringComparison.OrdinalIgnoreCase))
                {
                    string rel = rest.Substring(6);
                    if (minecraft) rel = MapModelRel(rel, LegacyMappings.BlockModelRenames);
                    rest = "block/" + rel;
                    changed = true;
                }
                else if (rest.StartsWith("blocks/", StringComparison.OrdinalIgnoreCase))
                {
                    string rel = rest.Substring(7);
                    if (minecraft) rel = MapModelRel(rel, LegacyMappings.BlockModelRenames);
                    rest = "block/" + rel;
                    changed = true;
                }
                else if (!rest.StartsWith("item/", StringComparison.OrdinalIgnoreCase))
                {
                    string rel = rest;
                    if (minecraft) rel = MapModelRel(rel, LegacyMappings.BlockModelRenames);
                    rest = "block/" + rel;
                    changed = true;
                }
            }

            if (!changed) return value;
            if (minecraft) return rest;
            return ns + rest;
        }

        private static string RewriteTextureReference(string value, Context ctx)
        {
            if (String.IsNullOrEmpty(value)) return value;
            string ns;
            string rest;
            SplitNamespace(value, out ns, out rest);
            bool minecraft = ns.Length == 0 ||
                             String.Equals(ns, "minecraft:", StringComparison.OrdinalIgnoreCase);
            bool changed = false;

            if (ctx.GrassDown && minecraft &&
                String.Equals(rest, "block/short_grass", StringComparison.OrdinalIgnoreCase))
            {
                rest = "block/grass";
                changed = true;
            }

            if (ctx.FlattenDown)
            {
                if (String.Equals(rest, "block/grass_block", StringComparison.OrdinalIgnoreCase))
                {
                    rest = "block/grass_normal";
                    changed = true;
                }
                else if (rest.StartsWith("block/", StringComparison.OrdinalIgnoreCase) &&
                    !rest.StartsWith("blocks/", StringComparison.OrdinalIgnoreCase))
                {
                    string rel = rest.Substring(6);
                    if (minecraft) rel = ReverseTextureRel(rel, LegacyMappings.BlockTextureRenames);
                    rest = "blocks/" + rel;
                    changed = true;
                }
                else if (rest.StartsWith("item/", StringComparison.OrdinalIgnoreCase) &&
                         !rest.StartsWith("items/", StringComparison.OrdinalIgnoreCase))
                {
                    string rel = rest.Substring(5);
                    if (minecraft) rel = ReverseTextureRel(rel, LegacyMappings.ItemTextureRenames);
                    rest = "items/" + rel;
                    changed = true;
                }
                else if (minecraft && rest.StartsWith("entity/", StringComparison.OrdinalIgnoreCase))
                {
                    string rel = rest.Substring(7);
                    string mapped = ReverseFullRel(LegacyMappings.EntityTextureRenames, StripExtension(rel));
                    if (mapped != null)
                    {
                        rest = "entity/" + mapped + ExtensionOf(rel);
                        changed = true;
                    }
                }
            }

            if (ctx.FlattenUp)
            {
                if (rest.StartsWith("blocks/", StringComparison.OrdinalIgnoreCase))
                {
                    string rel = rest.Substring(7);
                    if (minecraft) rel = MapTextureRel(rel, LegacyMappings.BlockTextureRenames);
                    rest = "block/" + rel;
                    changed = true;
                }
                else if (rest.StartsWith("items/", StringComparison.OrdinalIgnoreCase))
                {
                    string rel = rest.Substring(6);
                    if (minecraft) rel = MapTextureRel(rel, LegacyMappings.ItemTextureRenames);
                    rest = "item/" + rel;
                    changed = true;
                }
                else if (minecraft && rest.StartsWith("block/", StringComparison.OrdinalIgnoreCase))
                {
                    string rel = MapTextureRel(rest.Substring(6), LegacyMappings.BlockTextureRenames);
                    rest = "block/" + rel;
                    changed = true;
                }
                else if (minecraft && rest.StartsWith("item/", StringComparison.OrdinalIgnoreCase))
                {
                    string rel = MapTextureRel(rest.Substring(5), LegacyMappings.ItemTextureRenames);
                    rest = "item/" + rel;
                    changed = true;
                }
                else if (minecraft && rest.StartsWith("entity/", StringComparison.OrdinalIgnoreCase))
                {
                    string rel = rest.Substring(7);
                    string mapped = MapFullRel(LegacyMappings.EntityTextureRenames, StripExtension(rel));
                    if (mapped != null)
                    {
                        rest = "entity/" + mapped + ExtensionOf(rel);
                        changed = true;
                    }
                }
            }

            if (ctx.GrassUp && minecraft &&
                String.Equals(rest, "block/grass", StringComparison.OrdinalIgnoreCase))
            {
                rest = "block/short_grass";
                changed = true;
            }

            return changed ? ns + rest : value;
        }

        private static string MapModelRel(string rel, Dictionary<string, string> map)
        {
            if (String.Equals(rel, "grass_normal", StringComparison.OrdinalIgnoreCase))
                return "grass_block";
            string mapped = MapFullRel(map, rel);
            return mapped == null ? rel : mapped;
        }

        private static string ReverseModelRel(string rel)
        {
            // 1.8 model names that differ from both 1.12 and 1.13 names.
            if (String.Equals(rel, "grass_block", StringComparison.OrdinalIgnoreCase))
                return "grass_normal";
            if (String.Equals(rel, "grass", StringComparison.OrdinalIgnoreCase))
                return "tallgrass";
            if (String.Equals(rel, "tall_grass_bottom", StringComparison.OrdinalIgnoreCase))
                return "double_plant_grass_bottom";
            if (String.Equals(rel, "tall_grass_top", StringComparison.OrdinalIgnoreCase))
                return "double_plant_grass_top";
            if (String.Equals(rel, "large_fern_bottom", StringComparison.OrdinalIgnoreCase))
                return "double_plant_fern_bottom";
            if (String.Equals(rel, "large_fern_top", StringComparison.OrdinalIgnoreCase))
                return "double_plant_fern_top";
            if (String.Equals(rel, "sunflower_bottom", StringComparison.OrdinalIgnoreCase))
                return "double_plant_sunflower_bottom";
            if (String.Equals(rel, "sunflower_top", StringComparison.OrdinalIgnoreCase))
                return "double_plant_sunflower_top";
            if (String.Equals(rel, "sunflower_front", StringComparison.OrdinalIgnoreCase))
                return "double_plant_sunflower_front";
            if (String.Equals(rel, "sunflower_back", StringComparison.OrdinalIgnoreCase))
                return "double_plant_sunflower_back";
            if (String.Equals(rel, "lilac_bottom", StringComparison.OrdinalIgnoreCase))
                return "double_plant_syringa_bottom";
            if (String.Equals(rel, "lilac_top", StringComparison.OrdinalIgnoreCase))
                return "double_plant_syringa_top";
            if (String.Equals(rel, "rose_bush_bottom", StringComparison.OrdinalIgnoreCase))
                return "double_plant_rose_bottom";
            if (String.Equals(rel, "rose_bush_top", StringComparison.OrdinalIgnoreCase))
                return "double_plant_rose_top";
            if (String.Equals(rel, "peony_bottom", StringComparison.OrdinalIgnoreCase))
                return "double_plant_paeonia_bottom";
            if (String.Equals(rel, "peony_top", StringComparison.OrdinalIgnoreCase))
                return "double_plant_paeonia_top";
            string mapped = ReverseFullRel(LegacyMappings.BlockModelRenames, rel);
            return mapped == null ? rel : mapped;
        }

        private static string MapItemModelRel(string rel)
        {
            string mapped = MapFullRel(LegacyMappings.ItemModelRenames, rel);
            if (mapped == null)
                mapped = MapFullRel(LegacyMappings.ItemTextureRenames, rel);
            return mapped == null ? rel : mapped;
        }

        private static string ReverseItemModelRel(string rel)
        {
            string mapped = ReverseFullRel(LegacyMappings.ItemModelRenames, rel);
            if (mapped == null)
                mapped = ReverseFullRel(LegacyMappings.ItemTextureRenames, rel);
            return mapped == null ? rel : mapped;
        }

        private static bool SplitAssets(string path, out string ns, out string rest)
        {
            ns = null;
            rest = null;
            if (!path.StartsWith("assets/", StringComparison.OrdinalIgnoreCase)) return false;
            int slash = path.IndexOf('/', 7);
            if (slash < 0 || slash == path.Length - 1) return false;
            ns = path.Substring(7, slash - 7);
            rest = path.Substring(slash + 1);
            return true;
        }

        private static string MapTextureRel(string rel, Dictionary<string, string> map)
        {
            if (map == null) return rel;
            string baseName = StripKnownTextureExtension(rel);
            string ext = rel.Substring(baseName.Length);
            string directory = "";
            int slash = baseName.LastIndexOf('/');
            if (slash >= 0)
            {
                directory = baseName.Substring(0, slash + 1);
                baseName = baseName.Substring(slash + 1);
            }
            string mapped;
            if (map.TryGetValue(baseName, out mapped))
                return directory + mapped + ext;
            return rel;
        }

        private static string ReverseTextureRel(string rel, Dictionary<string, string> map)
        {
            if (map == null) return rel;
            Dictionary<string, string> reverse = ReverseMap(map);
            string baseName = StripKnownTextureExtension(rel);
            string ext = rel.Substring(baseName.Length);
            string directory = "";
            int slash = baseName.LastIndexOf('/');
            if (slash >= 0)
            {
                directory = baseName.Substring(0, slash + 1);
                baseName = baseName.Substring(slash + 1);
            }
            string mapped;
            if (reverse.TryGetValue(baseName, out mapped))
                return directory + mapped + ext;
            return rel;
        }

        private static string MapJsonRel(string rel, Dictionary<string, string> map)
        {
            string noExt = rel.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                ? rel.Substring(0, rel.Length - 5) : rel;
            string mapped = MapFullRel(map, noExt);
            if (mapped == null) return null;
            return mapped + ".json";
        }

        private static string ReverseJsonRel(string rel, Dictionary<string, string> map)
        {
            string noExt = rel.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                ? rel.Substring(0, rel.Length - 5) : rel;
            string mapped = ReverseFullRel(map, noExt);
            if (mapped == null) return null;
            return mapped + ".json";
        }

        private static string MapFullRel(Dictionary<string, string> map, string rel)
        {
            if (map == null) return null;
            string mapped;
            if (map.TryGetValue(rel, out mapped)) return mapped;
            int slash = rel.LastIndexOf('/');
            if (slash >= 0)
            {
                string name = rel.Substring(slash + 1);
                if (map.TryGetValue(name, out mapped))
                    return rel.Substring(0, slash + 1) + mapped;
            }
            return null;
        }

        private static string ReverseFullRel(Dictionary<string, string> map, string rel)
        {
            if (map == null) return null;
            Dictionary<string, string> reverse = ReverseMap(map);
            string mapped;
            if (reverse.TryGetValue(rel, out mapped)) return mapped;
            int slash = rel.LastIndexOf('/');
            if (slash >= 0)
            {
                string name = rel.Substring(slash + 1);
                if (reverse.TryGetValue(name, out mapped))
                    return rel.Substring(0, slash + 1) + mapped;
            }
            return null;
        }

        private static readonly Dictionary<Dictionary<string, string>, Dictionary<string, string>> ReverseCache =
            new Dictionary<Dictionary<string, string>, Dictionary<string, string>>();

        private static Dictionary<string, string> ReverseMap(Dictionary<string, string> map)
        {
            lock (ReverseCache)
            {
                Dictionary<string, string> reverse;
                if (ReverseCache.TryGetValue(map, out reverse)) return reverse;
                reverse = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (KeyValuePair<string, string> pair in map)
                {
                    if (!reverse.ContainsKey(pair.Value))
                        reverse[pair.Value] = pair.Key;
                }
                ReverseCache[map] = reverse;
                return reverse;
            }
        }

        private static string StripExtension(string rel)
        {
            int dot = rel.LastIndexOf('.');
            int slash = rel.LastIndexOf('/');
            if (dot > slash) return rel.Substring(0, dot);
            return rel;
        }

        private static string ExtensionOf(string rel)
        {
            int dot = rel.LastIndexOf('.');
            int slash = rel.LastIndexOf('/');
            if (dot > slash) return rel.Substring(dot);
            return "";
        }

        private static string StripKnownTextureExtension(string rel)
        {
            if (rel.EndsWith(".png.mcmeta", StringComparison.OrdinalIgnoreCase))
                return rel.Substring(0, rel.Length - ".png.mcmeta".Length);
            if (rel.EndsWith(".tga.mcmeta", StringComparison.OrdinalIgnoreCase))
                return rel.Substring(0, rel.Length - ".tga.mcmeta".Length);
            if (rel.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                return rel.Substring(0, rel.Length - 4);
            if (rel.EndsWith(".tga", StringComparison.OrdinalIgnoreCase))
                return rel.Substring(0, rel.Length - 4);
            if (rel.EndsWith(".mcmeta", StringComparison.OrdinalIgnoreCase))
                return rel.Substring(0, rel.Length - 7);
            return StripExtension(rel);
        }

        private static bool IsLangPath(string path)
        {
            return path.StartsWith("assets/", StringComparison.OrdinalIgnoreCase) &&
                   path.IndexOf("/lang/", StringComparison.OrdinalIgnoreCase) > 0 &&
                   path.EndsWith(".lang", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsLangJsonPath(string path)
        {
            return path.StartsWith("assets/", StringComparison.OrdinalIgnoreCase) &&
                   path.IndexOf("/lang/", StringComparison.OrdinalIgnoreCase) > 0 &&
                   path.EndsWith(".json", StringComparison.OrdinalIgnoreCase);
        }

        private static string LangJsonPath(string path)
        {
            int slash = path.LastIndexOf('/');
            string dir = path.Substring(0, slash + 1);
            string file = path.Substring(slash + 1);
            string locale = file.Substring(0, file.Length - 5);
            return dir + locale.ToLowerInvariant() + ".json";
        }

        private static string LangLegacyPath(string path)
        {
            int slash = path.LastIndexOf('/');
            string dir = path.Substring(0, slash + 1);
            string file = path.Substring(slash + 1);
            string locale = file.Substring(0, file.Length - 5);
            return dir + LocaleToLegacy(locale) + ".lang";
        }

        private static string LocaleToLegacy(string locale)
        {
            string[] parts = locale.Split('_');
            if (parts.Length == 1) return parts[0].ToLowerInvariant();
            return parts[0].ToLowerInvariant() + "_" + parts[1].ToUpperInvariant();
        }

        private static string ConvertLangToJson(byte[] bytes, ConversionResult result, string fileName)
        {
            string text = PackInput.DecodeText(bytes);
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            var obj = new Dictionary<string, object>(StringComparer.Ordinal);
            int duplicates = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line.Length == 0) continue;
                if (line[0] == '#') continue;
                int eq = line.IndexOf('=');
                if (eq < 0) continue;
                string key = line.Substring(0, eq).Trim();
                string value = line.Substring(eq + 1);
                if (key.Length == 0) continue;
                if (obj.ContainsKey(key)) duplicates++;
                obj[key] = value;
            }
            if (duplicates > 0)
                result.AddWarning(fileName + " 中有 " + duplicates + " 个重复语言键，已保留最后一个值。");
            return JsonUtil.Serialize(obj, true);
        }

        private static string ConvertJsonToLang(string text, ConversionResult result, string fileName)
        {
            try
            {
                Dictionary<string, object> obj = JsonUtil.ParseObject(text);
                var sb = new StringBuilder();
                foreach (KeyValuePair<string, object> pair in obj)
                {
                    string value = pair.Value as string;
                    if (value == null)
                    {
                        if (pair.Value == null) value = "";
                        else value = System.Convert.ToString(pair.Value, CultureInfo.InvariantCulture);
                    }
                    sb.Append(pair.Key).Append('=').Append(value).Append('\n');
                }
                return sb.ToString();
            }
            catch (Exception ex)
            {
                result.AddWarning("无法把语言文件转换为 .lang，已跳过：" + fileName + "（" + ex.Message + "）");
                return null;
            }
        }

        private static ItemModelCandidate TryReadItemModel(string dest, byte[] content, ConversionResult result)
        {
            string ns;
            string rest;
            if (!SplitAssets(dest, out ns, out rest)) return null;
            if (!rest.StartsWith("models/item/", StringComparison.OrdinalIgnoreCase)) return null;
            string rel = rest.Substring("models/item/".Length);
            if (!rel.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) return null;
            rel = rel.Substring(0, rel.Length - 5);

            try
            {
                Dictionary<string, object> model = JsonUtil.ParseObject(PackInput.DecodeText(content));
                var candidate = new ItemModelCandidate();
                candidate.Namespace = ns;
                candidate.RelativePath = rel;
                candidate.OutputPath = "assets/" + ns + "/items/" + rel + ".json";
                candidate.Model = model;
                return candidate;
            }
            catch (Exception ex)
            {
                result.AddWarning("无法解析物品模型，跳过 items/ 生成：" + dest + "（" + ex.Message + "）");
                return null;
            }
        }

        private static Dictionary<string, object> BuildItemDefinition(ItemModelCandidate candidate,
            ConversionResult result, out string itemPath)
        {
            itemPath = candidate.OutputPath;
            string baseModel = candidate.Namespace + ":item/" + candidate.RelativePath;

            object overridesValue;
            object[] overrides = null;
            if (candidate.Model.TryGetValue("overrides", out overridesValue))
                overrides = overridesValue as object[];

            if (overrides == null || overrides.Length == 0)
                return SimpleItemDefinition(baseModel);

            var thresholds = new SortedDictionary<double, string>();
            bool complex = false;
            for (int i = 0; i < overrides.Length; i++)
            {
                Dictionary<string, object> entry = overrides[i] as Dictionary<string, object>;
                if (entry == null)
                {
                    complex = true;
                    continue;
                }
                object predicateValue;
                Dictionary<string, object> predicate = null;
                if (entry.TryGetValue("predicate", out predicateValue))
                    predicate = predicateValue as Dictionary<string, object>;
                if (predicate == null || predicate.Count != 1 || !predicate.ContainsKey("custom_model_data"))
                {
                    complex = true;
                    continue;
                }
                double threshold;
                if (!TryNumber(predicate["custom_model_data"], out threshold))
                {
                    complex = true;
                    continue;
                }
                string modelName = JsonUtil.GetString(entry, "model");
                if (String.IsNullOrEmpty(modelName))
                {
                    complex = true;
                    continue;
                }
                if (modelName.IndexOf(':') < 0) modelName = "minecraft:" + modelName;
                thresholds[threshold] = modelName;
            }

            if (thresholds.Count == 0)
            {
                if (complex)
                    result.AddWarning("物品模型 " + candidate.RelativePath + " 含有非 custom_model_data 的 overrides；已生成基础物品定义。");
                return SimpleItemDefinition(baseModel);
            }

            var dispatch = new Dictionary<string, object>(StringComparer.Ordinal);
            dispatch["type"] = "minecraft:range_dispatch";
            dispatch["property"] = "minecraft:custom_model_data";
            dispatch["fallback"] = SimpleModelObject(baseModel);
            var entries = new List<object>();
            foreach (KeyValuePair<double, string> pair in thresholds)
            {
                var item = new Dictionary<string, object>(StringComparer.Ordinal);
                item["threshold"] = pair.Key;
                item["model"] = SimpleModelObject(pair.Value);
                entries.Add(item);
            }
            dispatch["entries"] = entries;

            var root = new Dictionary<string, object>(StringComparer.Ordinal);
            root["model"] = dispatch;
            if (complex)
                result.AddWarning("物品模型 " + candidate.RelativePath + " 含有多余 predicate；仅转换了 custom_model_data 部分。");
            return root;
        }

        private static Dictionary<string, object> SimpleItemDefinition(string model)
        {
            var root = new Dictionary<string, object>(StringComparer.Ordinal);
            root["model"] = SimpleModelObject(model);
            return root;
        }

        private static Dictionary<string, object> SimpleModelObject(string model)
        {
            var obj = new Dictionary<string, object>(StringComparer.Ordinal);
            obj["type"] = "minecraft:model";
            obj["model"] = model;
            return obj;
        }

        private static bool TryNumber(object value, out double number)
        {
            number = 0;
            if (value == null) return false;
            if (value is int) { number = (int)value; return true; }
            if (value is long) { number = (long)value; return true; }
            if (value is double) { number = (double)value; return true; }
            if (value is decimal) { number = (double)(decimal)value; return true; }
            return Double.TryParse(System.Convert.ToString(value, CultureInfo.InvariantCulture),
                NumberStyles.Float, CultureInfo.InvariantCulture, out number);
        }

        private const string Legacy18TintedCross = @"{
  ""ambientocclusion"": false,
  ""textures"": {
    ""particle"": ""#cross""
  },
  ""elements"": [
    {
      ""from"": [0.8, 0, 8],
      ""to"": [15.2, 16, 8],
      ""rotation"": { ""origin"": [8, 8, 8], ""axis"": ""y"", ""angle"": 45, ""rescale"": true },
      ""shade"": false,
      ""faces"": {
        ""north"": { ""uv"": [0, 0, 16, 16], ""texture"": ""#cross"", ""tintindex"": 0 },
        ""south"": { ""uv"": [0, 0, 16, 16], ""texture"": ""#cross"", ""tintindex"": 0 }
      }
    },
    {
      ""from"": [8, 0, 0.8],
      ""to"": [8, 16, 15.2],
      ""rotation"": { ""origin"": [8, 8, 8], ""axis"": ""y"", ""angle"": 45, ""rescale"": true },
      ""shade"": false,
      ""faces"": {
        ""west"": { ""uv"": [0, 0, 16, 16], ""texture"": ""#cross"", ""tintindex"": 0 },
        ""east"": { ""uv"": [0, 0, 16, 16], ""texture"": ""#cross"", ""tintindex"": 0 }
      }
    }
  ]
}";

        private static string RenameShaderPath(string path, ref bool renamed)
        {
            if (!path.StartsWith("assets/", StringComparison.OrdinalIgnoreCase)) return path;
            int slash = path.IndexOf('/', 7);
            if (slash < 0) return path;
            string prefix = path.Substring(0, slash + 1);
            string rest = path.Substring(slash + 1);
            if (!rest.StartsWith("shaders/core/", StringComparison.OrdinalIgnoreCase)) return path;
            string name = rest.Substring("shaders/core/".Length);
            if (name.StartsWith("rendertype_clouds.", StringComparison.OrdinalIgnoreCase))
            {
                renamed = true;
                return prefix + "shaders/core/clouds." + name.Substring("rendertype_clouds.".Length);
            }
            if (name.StartsWith("rendertype_world_border.", StringComparison.OrdinalIgnoreCase))
            {
                renamed = true;
                return prefix + "shaders/core/world_border." + name.Substring("rendertype_world_border.".Length);
            }
            return path;
        }

        private static string MapLegacySoundEvent(string name, Context ctx)
        {
            string mapped = name;
            string old;
            if (ctx.SourceFormat <= 1 && LegacyMappings.SoundEventRenames19.TryGetValue(mapped, out old))
                mapped = old;
            if (LegacyMappings.SoundEventRenames113.TryGetValue(mapped, out old))
                mapped = old;
            if (ctx.TargetFormat >= 6 && LegacyMappings.SoundEventRenamesModern.TryGetValue(mapped, out old))
                mapped = old;
            return mapped;
        }

        private static string UpgradeLegacySoundsJson(string text, Context ctx, ConversionResult result, out bool changed)
        {
            changed = false;
            try
            {
                Dictionary<string, object> original = JsonUtil.ParseObject(text);
                Dictionary<string, object> output = new Dictionary<string, object>(StringComparer.Ordinal);
                int renamed = 0;
                foreach (KeyValuePair<string, object> pair in original)
                {
                    string newKey = MapLegacySoundEvent(pair.Key, ctx);
                    if (!String.Equals(newKey, pair.Key, StringComparison.Ordinal)) renamed++;
                    Dictionary<string, object> incoming = pair.Value as Dictionary<string, object>;
                    if (output.ContainsKey(newKey) && incoming != null)
                    {
                        Dictionary<string, object> existing = output[newKey] as Dictionary<string, object>;
                        MergeSoundEvent(existing, incoming);
                    }
                    else
                    {
                        output[newKey] = pair.Value;
                    }
                }
                if (renamed == 0) return text;
                changed = true;
                result.AddDetail("sounds.json：已转换 " + renamed + " 个旧版音效事件名（含 1.8→1.9、1.12→1.13 及后续改名）。");
                return JsonUtil.Serialize(output, true);
            }
            catch (Exception ex)
            {
                result.AddWarning("sounds.json 解析失败，已原样复制：" + ex.Message);
                return text;
            }
        }

        private static void MergeSoundEvent(Dictionary<string, object> existing, Dictionary<string, object> incoming)
        {
            if (existing == null) return;
            object a, b;
            if (existing.TryGetValue("sounds", out a) && incoming.TryGetValue("sounds", out b))
            {
                object[] aa = a as object[];
                object[] bb = b as object[];
                if (aa != null && bb != null)
                {
                    object[] merged = new object[aa.Length + bb.Length];
                    Array.Copy(aa, 0, merged, 0, aa.Length);
                    Array.Copy(bb, 0, merged, aa.Length, bb.Length);
                    existing["sounds"] = merged;
                }
            }
            else if (!existing.ContainsKey("sounds") && incoming.ContainsKey("sounds"))
            {
                existing["sounds"] = incoming["sounds"];
            }
            foreach (KeyValuePair<string, object> field in incoming)
            {
                if (String.Equals(field.Key, "sounds", StringComparison.Ordinal)) continue;
                if (!existing.ContainsKey(field.Key)) existing[field.Key] = field.Value;
            }
        }

        private static bool IsLegacyStarEntityPath(string path)
        {
            if (!path.StartsWith("assets/minecraft/shaders/core/", StringComparison.OrdinalIgnoreCase)) return false;
            string name = path.Substring("assets/minecraft/shaders/core/".Length).ToLowerInvariant();
            return name == "rendertype_entity_translucent_cull.vsh" ||
                   name == "rendertype_entity_translucent_cull.fsh" ||
                   name == "rendertype_entity_translucent_cull.json";
        }

        private static bool IsLegacyStarParticlePath(string path)
        {
            if (!path.StartsWith("assets/minecraft/shaders/core/", StringComparison.OrdinalIgnoreCase)) return false;
            string name = path.Substring("assets/minecraft/shaders/core/".Length).ToLowerInvariant();
            return name == "particle.vsh" || name == "particle.fsh" || name == "particle.json";
        }

        private static bool IsCoreShaderOverridePath(string path)
        {
            if (!path.StartsWith("assets/", StringComparison.OrdinalIgnoreCase)) return false;
            int slash = path.IndexOf('/', 7);
            if (slash < 0) return false;
            return path.Substring(slash + 1).StartsWith("shaders/core/", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsRemovedLegacyShaderPath(string path)
        {
            if (!path.StartsWith("assets/", StringComparison.OrdinalIgnoreCase)) return false;
            int slash = path.IndexOf('/', 7);
            if (slash < 0) return false;
            string rest = path.Substring(slash + 1);
            if (!rest.StartsWith("shaders/core/", StringComparison.OrdinalIgnoreCase)) return false;
            string name = rest.Substring("shaders/core/".Length);
            int dot = name.LastIndexOf('.');
            if (dot < 0) return false;
            string stem = name.Substring(0, dot);
            string ext = name.Substring(dot).ToLowerInvariant();
            if (ext != ".vsh" && ext != ".fsh" && ext != ".json" && ext != ".glsl") return false;
            return stem.StartsWith("rendertype_text", StringComparison.OrdinalIgnoreCase) ||
                   String.Equals(stem, "text_background", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsOitSensitiveShader(string path)
        {
            string ext = ExtensionOf(path).ToLowerInvariant();
            if (ext != ".vsh" && ext != ".fsh") return false;
            if (!path.StartsWith("assets/", StringComparison.OrdinalIgnoreCase)) return false;
            int slash = path.IndexOf('/', 7);
            if (slash < 0) return false;
            string rest = path.Substring(slash + 1);
            if (!rest.StartsWith("shaders/core/", StringComparison.OrdinalIgnoreCase)) return false;
            string name = rest.Substring("shaders/core/".Length).ToLowerInvariant();
            return name == "block.vsh" || name == "block.fsh" || name == "text.fsh" ||
                   name == "clouds.fsh" || name == "entity.fsh" || name == "particle.fsh" ||
                   name == "item.fsh" || name == "world_border.fsh" ||
                   name == "rendertype_beacon_beam.fsh";
        }

        private static bool IsShaderTextPath(string path)
        {
            if (!path.StartsWith("assets/", StringComparison.OrdinalIgnoreCase)) return false;
            if (path.IndexOf("/shaders/", StringComparison.OrdinalIgnoreCase) < 0) return false;
            string ext = ExtensionOf(path).ToLowerInvariant();
            return ext == ".vsh" || ext == ".fsh" || ext == ".glsl";
        }

        private static string DecodeShaderText(byte[] content)
        {
            if (content == null) return "";
            int start = 0;
            if (content.Length >= 3 && content[0] == 0xEF && content[1] == 0xBB && content[2] == 0xBF)
                start = 3;
            return Encoding.UTF8.GetString(content, start, content.Length - start);
        }

        private static string UpgradeShaderFor263(string text, string path, out bool changed)
        {
            changed = false;
            if (String.IsNullOrEmpty(text)) return text;
            string original = text;
            string newline = text.IndexOf("\r\n", StringComparison.Ordinal) >= 0 ? "\r\n" : "\n";

            text = Regex.Replace(text,
                @"(?m)#moj_import[ \t]*<([^>\r\n]+)>",
                "#include <$1>");
            text = Regex.Replace(text,
                @"(?m)#moj_import[ \t]*""([^""\r\n]+)""",
                "#include \"$1\"");
            text = Regex.Replace(text, @"\bB3D_IS_ZERO_TO_ONE\b", "RENDERPEARL_IS_ZERO_TO_ONE");

            string ext = ExtensionOf(path).ToLowerInvariant();
            if (ext == ".vsh" || ext == ".fsh")
            {
                if (Regex.IsMatch(text, @"GL_ARB_separate_shader_objects"))
                    text = Regex.Replace(text, @"GL_ARB_separate_shader_objects(\s*):\s*(enable|require)",
                        "GL_ARB_separate_shader_objects$1: require");
                else
                {
                    Match version = Regex.Match(text, @"(?m)^([ \t]*#version[^\r\n]*)(\r?\n)?");
                    if (version.Success)
                    {
                        string lineBreak = version.Groups[2].Success ? version.Groups[2].Value : newline;
                        int insertAt = version.Index + version.Length;
                        text = text.Insert(insertAt,
                            "#extension GL_ARB_separate_shader_objects : require" + lineBreak);
                    }
                }
            }

            text = AddShaderLocations(text);
            changed = !String.Equals(original, text, StringComparison.Ordinal);
            return text;
        }

        private static string AddShaderLocations(string text)
        {
            HashSet<int> usedIn = new HashSet<int>();
            HashSet<int> usedOut = new HashSet<int>();
            Regex existing = new Regex(
                @"(?m)^[ \t]*layout\s*\(\s*location\s*=\s*(\d+)\s*\)\s*(?:(?:flat|smooth|noperspective|centroid|sample|invariant|precise|highp|mediump|lowp)\s+)*(in|out)\s+");
            foreach (Match m in existing.Matches(text))
            {
                int loc = Int32.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                if (m.Groups[2].Value == "in") usedIn.Add(loc); else usedOut.Add(loc);
            }

            int nextIn = 0;
            int nextOut = 0;
            Regex declaration = new Regex(
                @"(?m)^(?<indent>[ \t]*)(?<pre>(?:(?:flat|smooth|noperspective|centroid|sample|invariant|precise|highp|mediump|lowp)\s+)*)(?<dir>in|out)\s+(?<rest>[^;{}\r\n]+);");
            return declaration.Replace(text, delegate(Match m)
            {
                string indent = m.Groups["indent"].Value;
                string pre = m.Groups["pre"].Value;
                string dir = m.Groups["dir"].Value;
                string rest = m.Groups["rest"].Value.Trim();
                int space = IndexOfWhitespace(rest);
                if (space < 0) return m.Value;
                string type = rest.Substring(0, space);
                string decls = rest.Substring(space + 1).Trim();
                string[] parts = decls.Split(',');
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < parts.Length; i++)
                {
                    string decl = parts[i].Trim();
                    if (decl.Length == 0) continue;
                    int loc;
                    if (dir == "in")
                    {
                        while (usedIn.Contains(nextIn)) nextIn++;
                        loc = nextIn++;
                        usedIn.Add(loc);
                    }
                    else
                    {
                        while (usedOut.Contains(nextOut)) nextOut++;
                        loc = nextOut++;
                        usedOut.Add(loc);
                    }
                    if (sb.Length > 0) sb.Append("\n");
                    sb.Append(indent).Append("layout(location = ").Append(loc).Append(") ")
                      .Append(pre).Append(dir).Append(' ').Append(type).Append(' ').Append(decl).Append(';');
                }
                return sb.ToString();
            });
        }

        private static int IndexOfWhitespace(string value)
        {
            for (int i = 0; i < value.Length; i++)
                if (Char.IsWhiteSpace(value[i])) return i;
            return -1;
        }

        private static bool IsLegacyWaterTexture(string path)
        {
            if (!String.Equals(path, "assets/minecraft/textures/blocks/water_still.png", StringComparison.OrdinalIgnoreCase) &&
                !String.Equals(path, "assets/minecraft/textures/blocks/water_flow.png", StringComparison.OrdinalIgnoreCase) &&
                !String.Equals(path, "assets/minecraft/textures/blocks/water_overlay.png", StringComparison.OrdinalIgnoreCase))
                return false;
            return true;
        }

        private static byte[] TintLegacyWater(byte[] content, string path, ConversionResult result, out bool changed)
        {
            changed = false;
            try
            {
                using (MemoryStream sourceStream = new MemoryStream(content))
                using (Bitmap source = new Bitmap(sourceStream))
                {
                    int pixels = source.Width * source.Height;
                    int step = Math.Max(1, pixels / 256);
                    bool grayscale = true;
                    for (int i = 0; i < pixels; i += step)
                    {
                        Color c = source.GetPixel(i % source.Width, i / source.Width);
                        if (c.A < 8) continue;
                        int max = Math.Max(c.R, Math.Max(c.G, c.B));
                        int min = Math.Min(c.R, Math.Min(c.G, c.B));
                        if (max - min > 18)
                        {
                            grayscale = false;
                            break;
                        }
                    }
                    if (!grayscale) return content;

                    using (Bitmap target = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb))
                    using (Graphics graphics = Graphics.FromImage(target))
                    {
                        graphics.CompositingMode = CompositingMode.SourceCopy;
                        graphics.Clear(Color.Transparent);
                        ColorMatrix matrix = new ColorMatrix(new float[][]
                        {
                            new float[] { 63f / 255f, 0f, 0f, 0f, 0f },
                            new float[] { 0f, 118f / 255f, 0f, 0f, 0f },
                            new float[] { 0f, 0f, 228f / 255f, 0f, 0f },
                            new float[] { 0f, 0f, 0f, 1f, 0f },
                            new float[] { 0f, 0f, 0f, 0f, 1f }
                        });
                        using (ImageAttributes attributes = new ImageAttributes())
                        {
                            attributes.SetColorMatrix(matrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                            graphics.DrawImage(source,
                                new Rectangle(0, 0, source.Width, source.Height),
                                0, 0, source.Width, source.Height,
                                GraphicsUnit.Pixel, attributes);
                        }
                        using (MemoryStream output = new MemoryStream())
                        {
                            target.Save(output, ImageFormat.Png);
                            changed = true;
                            result.AddDetail("已为 1.8 着色水纹理：" + Path.GetFileName(path));
                            return output.ToArray();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                result.AddWarning("旧版水纹理着色失败，已原样复制：" + path + "（" + ex.Message + "）");
                return content;
            }
        }

        private static void AddFromSource(ZipArchive zip, string name, PackInput input, PackFile file)
        {
            ZipArchiveEntry entry = zip.CreateEntry(name, CompressionLevel.Optimal);
            SetTimestamp(entry, file.LastWriteTime);
            using (Stream source = input.OpenRead(file))
            using (Stream target = entry.Open())
            {
                source.CopyTo(target, 81920);
            }
        }

        private static void AddText(ZipArchive zip, string name, string text, DateTime timestamp)
        {
            AddBytes(zip, name, Utf8NoBom.GetBytes(text), timestamp);
        }

        private static void AddBytes(ZipArchive zip, string name, byte[] bytes, DateTime timestamp)
        {
            ZipArchiveEntry entry = zip.CreateEntry(name, CompressionLevel.Optimal);
            SetTimestamp(entry, timestamp);
            using (Stream stream = entry.Open())
            {
                stream.Write(bytes, 0, bytes.Length);
            }
        }

        private static void SetTimestamp(ZipArchiveEntry entry, DateTime timestamp)
        {
            DateTime safe = timestamp;
            if (safe.Year < 1980) safe = new DateTime(1980, 1, 1, 0, 0, 0, DateTimeKind.Local);
            if (safe.Year > 2107) safe = new DateTime(2107, 12, 31, 23, 59, 58, DateTimeKind.Local);
            try { entry.LastWriteTime = new DateTimeOffset(safe); }
            catch { }
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch { }
        }

        public static string SuggestOutputPath(string inputPath, VersionInfo target)
        {
            if (String.IsNullOrEmpty(inputPath) || target == null) return "";
            string full = Path.GetFullPath(inputPath);
            string dir;
            string baseName;
            if (Directory.Exists(full))
            {
                dir = Path.GetDirectoryName(full.TrimEnd('\\', '/'));
                baseName = Path.GetFileName(full.TrimEnd('\\', '/'));
            }
            else
            {
                dir = Path.GetDirectoryName(full);
                baseName = Path.GetFileNameWithoutExtension(full);
            }
            if (String.IsNullOrEmpty(dir)) dir = Directory.GetCurrentDirectory();
            if (String.IsNullOrEmpty(baseName)) baseName = "resourcepack";
            string candidate = Path.Combine(dir, baseName + "_to_" + target.FileTag + ".zip");
            if (!File.Exists(candidate)) return candidate;
            for (int i = 2; i < 1000; i++)
            {
                candidate = Path.Combine(dir, baseName + "_to_" + target.FileTag + " (" + i + ").zip");
                if (!File.Exists(candidate)) return candidate;
            }
            return Path.Combine(dir, baseName + "_to_" + target.FileTag + "_" +
                DateTime.Now.ToString("HHmmss", CultureInfo.InvariantCulture) + ".zip");
        }
    }
}

