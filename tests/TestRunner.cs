using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using MCResourcePackConverter;

namespace MCResourcePackConverter.Tests
{
    internal static class TestRunner
    {
        private static readonly List<string> Log = new List<string>();
        private static string Work;

        private static int Main(string[] args)
        {
            Work = args.Length > 0 ? Path.GetFullPath(args[0]) : Path.Combine(Path.GetTempPath(), "mc-converter-tests");
            Directory.CreateDirectory(Work);
            string resultFile = Path.Combine(Work, "self-test-result.txt");
            try
            {
                RunAll();
                Log.Add("PASS");
                File.WriteAllText(resultFile, String.Join("\n", Log.ToArray()), Encoding.UTF8);
                Console.WriteLine("PASS");
                return 0;
            }
            catch (Exception ex)
            {
                Log.Add("FAIL: " + ex);
                File.WriteAllText(resultFile, String.Join("\n", Log.ToArray()), Encoding.UTF8);
                Console.Error.WriteLine(ex);
                return 1;
            }
        }

        private static void RunAll()
        {
            TestLegacyToModern();
            TestLegacyToItemDefinitions();
            TestFolderInput();
            TestVersionCatalogMerge();
            TestShader263Upgrade();
            TestLegacyStarShaderPort();
            TestLegacySoundEvents();
            TestBinaryIntegrity();
            TestLegacy18Downgrade();
            TestModernMetadata();
            TestItemDefinitions();
            TestDowngrade();
            TestOverwrite();
            TestInvalidPack();
        }

        private static void TestLegacyToModern()
        {
            string source = Path.Combine(Work, "legacy.zip");
            CreateLegacyPack(source);
            string before = Sha256(source);

            string output = Path.Combine(Work, "legacy_to_1.20.6.zip");
            Delete(output);
            var options = new ConversionOptions();
            options.InputPath = source;
            options.OutputPath = output;
            options.Target = VersionCatalog.FindByFormat(32);
            options.SmartLayout = true;
            options.GenerateItemDefinitions = true;
            var converter = new PackConverter();
            ConversionResult result = converter.Convert(options);
            Check(result.Success, "legacy conversion failed: " + result.Error);
            Check(result.SourceFormat == 3, "expected source format 3, got " + result.SourceFormat);
            Check(result.RenamedFiles > 0, "expected renamed files");
            Check(result.LanguageFiles == 1, "expected one language conversion");
            using (ZipArchive soundZip = ZipFile.OpenRead(output))
            {
                string sounds = Read(soundZip, "assets/minecraft/sounds.json");
                Check(sounds.IndexOf("block.note_block.pling", StringComparison.Ordinal) >= 0, "legacy sound event not renamed: " + sounds);
                Check(sounds.IndexOf("entity.enderman.stare", StringComparison.Ordinal) >= 0, "legacy entity sound event not renamed: " + sounds);
                Check(sounds.IndexOf("custom.keep", StringComparison.Ordinal) >= 0, "custom sound event was lost: " + sounds);
            }
            Check(Sha256(source) == before, "source zip was modified");

            using (ZipArchive zip = ZipFile.OpenRead(output))
            {
                Check(Has(zip, "pack.mcmeta"), "pack.mcmeta missing");
                Check(Has(zip, "assets/minecraft/textures/block/grass_block_top.png"), "grass_top not flattened");
                Check(Has(zip, "assets/minecraft/textures/block/short_grass.png"), "short_grass texture missing");
                Check(Has(zip, "assets/minecraft/textures/item/golden_apple.png"), "golden apple not flattened");
                Check(Has(zip, "assets/minecraft/textures/entity/end_crystal/end_crystal.png"), "entity rename failed");
                Check(Has(zip, "assets/minecraft/textures/entity/end_crystal/end_crystal.png.mcmeta"), "entity animation mcmeta was not renamed with its texture");
                Check(Has(zip, "assets/minecraft/blockstates/short_grass.json"), "short_grass blockstate missing");
                Check(Has(zip, "assets/minecraft/models/block/short_grass.json"), "short_grass model missing");
                Check(Has(zip, "assets/minecraft/models/item/golden_apple.json"), "golden apple model rename failed");
                Check(Has(zip, "assets/minecraft/lang/en_us.json"), "lang json missing");
                Check(!Has(zip, "assets/minecraft/textures/blocks/grass_top.png"), "old blocks folder remains");

                string meta = Read(zip, "pack.mcmeta");
                Dictionary<string, object> metaObj = JsonUtil.ParseObject(meta);
                Dictionary<string, object> pack = (Dictionary<string, object>)metaObj["pack"];
                Check(JsonUtil.GetInt(pack, "pack_format", -1) == 32, "wrong pack_format: " + meta);
                Check(!pack.ContainsKey("min_format"), "unexpected min_format");

                string custom = Read(zip, "assets/minecraft/models/block/custom.json");
                Check(custom.IndexOf("block/stone", StringComparison.Ordinal) >= 0, "texture ref not rewritten: " + custom);

                string lang = Read(zip, "assets/minecraft/lang/en_us.json");
                Check(lang.IndexOf("container.inventory", StringComparison.Ordinal) >= 0, "lang content missing: " + lang);
                Check(lang.IndexOf("苹果", StringComparison.Ordinal) >= 0, "Chinese lang value was corrupted: " + lang);
                Check(meta.IndexOf("中文材质包测试", StringComparison.Ordinal) >= 0, "Chinese description was corrupted: " + meta);
            }
        }

        private static void TestLegacyToItemDefinitions()
        {
            string source = Path.Combine(Work, "legacy.zip");
            string output = Path.Combine(Work, "legacy_to_1.21.4.zip");
            Delete(output);
            var options = new ConversionOptions();
            options.InputPath = source;
            options.OutputPath = output;
            options.Target = VersionCatalog.FindByFormat(46);
            options.SmartLayout = true;
            options.GenerateItemDefinitions = true;
            ConversionResult result = new PackConverter().Convert(options);
            Check(result.Success, "legacy item conversion failed: " + result.Error);
            using (ZipArchive zip = ZipFile.OpenRead(output))
            {
                Check(Has(zip, "assets/minecraft/models/item/golden_apple.json"), "golden apple model missing");
                Check(Has(zip, "assets/minecraft/items/golden_apple.json"), "golden apple item definition missing");
                string def = Read(zip, "assets/minecraft/items/golden_apple.json");
                Check(def.IndexOf("minecraft:item/golden_apple", StringComparison.Ordinal) >= 0,
                    "item definition does not reference renamed model: " + def);
                Check(def.IndexOf("range_dispatch", StringComparison.Ordinal) >= 0,
                    "legacy custom_model_data override was not converted: " + def);
            }
        }

        private static void TestFolderInput()
        {
            string sourceZip = Path.Combine(Work, "legacy.zip");
            string folder = Path.Combine(Work, "legacy-folder");
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            ZipFile.ExtractToDirectory(sourceZip, folder);
            string output = Path.Combine(Work, "folder_to_1.21.8.zip");
            Delete(output);
            var options = new ConversionOptions();
            options.InputPath = folder;
            options.OutputPath = output;
            options.Target = VersionCatalog.FindByFormat(64);
            options.SmartLayout = true;
            options.GenerateItemDefinitions = true;
            ConversionResult result = new PackConverter().Convert(options);
            Check(result.Success, "folder conversion failed: " + result.Error);
            using (ZipArchive zip = ZipFile.OpenRead(output))
            {
                Check(Has(zip, "assets/minecraft/textures/block/grass_block_top.png"), "folder: flatten failed");
                Check(Has(zip, "assets/minecraft/items/golden_apple.json"), "folder: item definition missing");
                Dictionary<string, object> metaObj = JsonUtil.ParseObject(Read(zip, "pack.mcmeta"));
                Dictionary<string, object> pack = (Dictionary<string, object>)metaObj["pack"];
                Check(JsonUtil.GetInt(pack, "pack_format", -1) == 64, "folder: wrong target format");
            }
        }

        private static void TestVersionCatalogMerge()
        {
            int baseCount = VersionCatalog.All.Length;
            int baseFormat = VersionCatalog.Latest.Format;
            string json = "[{\"id\":\"99.1\",\"type\":\"release\",\"release_time\":\"2027-01-01T00:00:00+00:00\",\"resource_pack_version\":105,\"resource_pack_version_minor\":0}]";
            int added = VersionCatalogUpdater.ApplyJson(json);
            Check(added == 1, "online catalog did not add a new format: " + added);
            Check(VersionCatalog.All.Length == baseCount + 1, "catalog length not updated");
            Check(VersionCatalog.Latest.Format == 105, "latest format not updated");
            Check(VersionCatalog.FindByFormat(105) != null, "new format not findable");
            int addedAgain = VersionCatalogUpdater.ApplyJson(json);
            Check(addedAgain == 0, "duplicate catalog entry was added");
            VersionCatalog.Reset();
            Check(VersionCatalog.All.Length == baseCount, "catalog reset failed");
            Check(VersionCatalog.Latest.Format == baseFormat, "latest format not restored");
        }

        private static void TestShader263Upgrade()
        {
            string source = Path.Combine(Work, "shader263.zip");
            Delete(source);
            string posV = "#version 330\n\n#moj_import <minecraft:fog.glsl>\n#moj_import <minecraft:dynamictransforms.glsl>\n#moj_import <minecraft:projection.glsl>\n\nin vec3 Position;\n\nout float sphericalVertexDistance;\nout float cylindricalVertexDistance;\n\nvoid main() {\n    gl_Position = ProjMat * ModelViewMat * vec4(Position, 1.0);\n}\n";
            string posF = "#version 330\n\n#moj_import <minecraft:fog.glsl>\n\nin float sphericalVertexDistance;\nin float cylindricalVertexDistance;\n\nout vec4 fragColor;\n\nvoid main() {\n    fragColor = vec4(1.0);\n}\n";
            string blit = "#version 330\n\nuniform sampler2D InSampler;\n\nin vec2 texCoord;\n\nout vec4 fragColor;\n\nvoid main() {\n    fragColor = texture(InSampler, texCoord);\n}\n";
            string textV = "#version 330\n#moj_import <minecraft:projection.glsl>\nin vec3 Position;\nin vec4 Color;\nin vec2 UV0;\nin ivec2 UV2;\nout float sphericalVertexDistance;\nout float cylindricalVertexDistance;\nout vec4 vertexColor;\nout vec2 texCoord0;\nvoid main() {}\n";
            using (ZipArchive zip = ZipFile.Open(source, ZipArchiveMode.Create))
            {
                Write(zip, "pack.mcmeta", "{\"pack\":{\"min_format\":[75,0],\"max_format\":75,\"description\":\"shader 26.3\"}}");
                Write(zip, "assets/minecraft/shaders/core/position.vsh", posV);
                Write(zip, "assets/minecraft/shaders/core/position.fsh", posF);
                Write(zip, "assets/minecraft/shaders/post/blit.fsh", blit);
                Write(zip, "assets/minecraft/shaders/core/text.vsh", textV);
                Write(zip, "assets/minecraft/shaders/core/rendertype_text.vsh", "#version 330\nin vec3 Position;\nout vec4 vertexColor;\nvoid main() {}\n");
                Write(zip, "assets/minecraft/shaders/core/rendertype_text.fsh", "#version 330\nin vec4 vertexColor;\nout vec4 fragColor;\nvoid main() {}\n");
                Write(zip, "assets/minecraft/shaders/core/rendertype_text.json", "{}");
                Write(zip, "assets/minecraft/shaders/core/text_background.fsh", "#version 330\nvoid main() {}\n");
                Write(zip, "assets/minecraft/shaders/core/rendertype_clouds.vsh", "#version 330\nin vec3 Position;\nvoid main() {}\n");
                Write(zip, "assets/minecraft/shaders/core/rendertype_clouds.fsh", "#version 330\nout vec4 fragColor;\nvoid main() {}\n");
                Write(zip, "assets/minecraft/shaders/core/block.fsh", "#version 330\nout vec4 fragColor;\nvoid main() { fragColor = vec4(1.0); }\n");
            }

            string output = Path.Combine(Work, "shader263_to_26.3.zip");
            Delete(output);
            var options = new ConversionOptions();
            options.InputPath = source;
            options.OutputPath = output;
            options.Target = VersionCatalog.FindByFormat(97);
            options.SmartLayout = true;
            options.SafeShaderFallback = false;
            ConversionResult result = new PackConverter().Convert(options);
            Check(result.Success, "26.3 shader conversion failed: " + result.Error);
            using (ZipArchive zip = ZipFile.OpenRead(output))
            {
                string v = Read(zip, "assets/minecraft/shaders/core/position.vsh");
                Check(v.IndexOf("#extension GL_ARB_separate_shader_objects : require", StringComparison.Ordinal) >= 0, "missing ShaderC extension: " + v);
                Check(v.IndexOf("#include <minecraft:fog.glsl>", StringComparison.Ordinal) >= 0, "old include not rewritten: " + v);
                Check(v.IndexOf("layout(location = 0) in vec3 Position;", StringComparison.Ordinal) >= 0, "vertex input location missing: " + v);
                Check(v.IndexOf("layout(location = 0) out float sphericalVertexDistance;", StringComparison.Ordinal) >= 0, "vertex output location missing: " + v);
                Check(v.IndexOf("layout(location = 1) out float cylindricalVertexDistance;", StringComparison.Ordinal) >= 0, "second vertex output location missing: " + v);
                string f = Read(zip, "assets/minecraft/shaders/core/position.fsh");
                Check(f.IndexOf("layout(location = 0) in float sphericalVertexDistance;", StringComparison.Ordinal) >= 0, "fragment input location missing: " + f);
                Check(f.IndexOf("layout(location = 0) out vec4 fragColor;", StringComparison.Ordinal) >= 0, "fragment output location missing: " + f);
                string post = Read(zip, "assets/minecraft/shaders/post/blit.fsh");
                Check(post.IndexOf("layout(location = 0) in vec2 texCoord;", StringComparison.Ordinal) >= 0, "post shader location missing: " + post);
                Check(post.IndexOf("layout(location = 0) out vec4 fragColor;", StringComparison.Ordinal) >= 0, "post shader output missing: " + post);
                Check(!Has(zip, "assets/minecraft/shaders/core/rendertype_text.vsh"), "old text shader not removed");
                Check(!Has(zip, "assets/minecraft/shaders/core/text_background.fsh"), "removed text_background shader still present");
                Check(Has(zip, "assets/minecraft/shaders/core/clouds.vsh"), "cloud shader not renamed");
                Check(!Has(zip, "assets/minecraft/shaders/core/block.fsh"), "old OIT block shader not removed");
                Check(Has(zip, "assets/minecraft/shaders/core/world_border.vsh") == false, "unexpected world border");
                string text = Read(zip, "assets/minecraft/shaders/core/text.vsh");
                Check(text.IndexOf("layout(location = 2) in vec2 UV0;", StringComparison.Ordinal) >= 0, "text shader locations incorrect: " + text);
                string meta = Read(zip, "pack.mcmeta");
                Check(meta.IndexOf("97", StringComparison.Ordinal) >= 0 && meta.IndexOf("min_format", StringComparison.Ordinal) >= 0, "26.3 metadata wrong: " + meta);
                Check(meta.IndexOf("max_format\": [", StringComparison.Ordinal) >= 0, "26.3 max_format minor missing: " + meta);
            }

            string safeOutput = Path.Combine(Work, "shader263_safe_to_26.3.zip");
            Delete(safeOutput);
            options.OutputPath = safeOutput;
            options.SafeShaderFallback = true;
            ConversionResult safeResult = new PackConverter().Convert(options);
            Check(safeResult.Success, "26.3 safe shader conversion failed: " + safeResult.Error);
            using (ZipArchive zip = ZipFile.OpenRead(safeOutput))
            {
                Check(!Has(zip, "assets/minecraft/shaders/core/position.vsh"), "safe mode kept custom core shader");
                Check(!Has(zip, "assets/minecraft/shaders/core/text.vsh"), "safe mode kept custom text shader");
                Check(Has(zip, "assets/minecraft/shaders/post/blit.fsh"), "safe mode removed post shader");
                string post = Read(zip, "assets/minecraft/shaders/post/blit.fsh");
                Check(post.IndexOf("layout(location = 0) in vec2 texCoord;", StringComparison.Ordinal) >= 0, "safe mode did not upgrade post shader: " + post);
            }
        }

        private static void TestLegacyStarShaderPort()
        {
            string source = Path.Combine(Work, "starshader.zip");
            Delete(source);
            using (ZipArchive zip = ZipFile.Open(source, ZipArchiveMode.Create))
            {
                Write(zip, "pack.mcmeta", "{\"pack\":{\"pack_format\":15,\"description\":\"star effect\"}}");
                Write(zip, "assets/minecraft/shaders/core/rendertype_entity_translucent_cull.vsh", "#version 150\nin vec3 Position;\nvoid main() {}\n");
                Write(zip, "assets/minecraft/shaders/core/rendertype_entity_translucent_cull.fsh", "#version 150\n// STAR_SCROLL GLOW_WIDTH ich.a == 254 ich.a == 253\nout vec4 fragColor;\nvoid main() { fragColor = vec4(1.0); }\n");
                Write(zip, "assets/minecraft/shaders/core/particle.vsh", "#version 150\nin vec3 Position;\nvoid main() {}\n");
                Write(zip, "assets/minecraft/shaders/core/particle.fsh", "#version 150\n// ich.a == 250 fxTime\nout vec4 fragColor;\nvoid main() { fragColor = vec4(1.0); }\n");
            }

            string output = Path.Combine(Work, "starshader_to_26.3.zip");
            Delete(output);
            var options = new ConversionOptions();
            options.InputPath = source;
            options.OutputPath = output;
            options.Target = VersionCatalog.FindByFormat(97);
            options.SafeShaderFallback = true;
            ConversionResult result = new PackConverter().Convert(options);
            Check(result.Success, "star shader port failed: " + result.Error);
            using (ZipArchive zip = ZipFile.OpenRead(output))
            {
                Check(Has(zip, "assets/minecraft/shaders/core/entity.vsh"), "entity.vsh was not generated");
                Check(Has(zip, "assets/minecraft/shaders/core/entity.fsh"), "entity.fsh was not generated");
                Check(Has(zip, "assets/minecraft/shaders/core/particle.fsh"), "particle.fsh was not generated");
                Check(Has(zip, "assets/minecraft/shaders/core/item.vsh"), "item.vsh was not generated");
                Check(Has(zip, "assets/minecraft/shaders/core/item.fsh"), "item.fsh was not generated");
                Check(!Has(zip, "assets/minecraft/shaders/core/rendertype_entity_translucent_cull.fsh"), "old entity shader was not removed");
                string entity = Read(zip, "assets/minecraft/shaders/core/entity.fsh");
                Check(entity.IndexOf("STAR_SCROLL", StringComparison.Ordinal) >= 0, "starfield effect was lost: " + entity);
                Check(entity.IndexOf("OIT_ALPHA_ONLY", StringComparison.Ordinal) >= 0, "entity shader has no OIT support: " + entity);
                string particle = Read(zip, "assets/minecraft/shaders/core/particle.fsh");
                Check(particle.IndexOf("fxTime", StringComparison.Ordinal) >= 0, "particle effect was lost: " + particle);
                Check(particle.IndexOf("OIT_ALPHA_ONLY", StringComparison.Ordinal) >= 0, "particle shader has no OIT support: " + particle);
            }
        }

        private static void TestLegacySoundEvents()
        {
            string source = Path.Combine(Work, "legacy_sounds_1.8.9.zip");
            Delete(source);
            using (ZipArchive zip = ZipFile.Open(source, ZipArchiveMode.Create))
            {
                Write(zip, "pack.mcmeta", "{\"pack\":{\"pack_format\":1,\"description\":\"legacy sounds\"}}");
                Write(zip, "assets/minecraft/sounds.json",
                    "{\"random.click\":{\"sounds\":[\"random/click\"]},\"dig.grass\":{\"sounds\":[\"dig/grass1\"]},\"note.pling\":{\"sounds\":[\"note/pling\"]},\"mob.zombie.say\":{\"sounds\":[\"mob/zombie/say1\"]},\"custom.sound\":{\"sounds\":[\"custom/sound\"]}}");
            }
            string output = Path.Combine(Work, "legacy_sounds_1.8.9_to_26.3.zip");
            Delete(output);
            var options = new ConversionOptions();
            options.InputPath = source;
            options.OutputPath = output;
            options.Target = VersionCatalog.FindByFormat(97);
            ConversionResult result = new PackConverter().Convert(options);
            Check(result.Success, "legacy sound conversion failed: " + result.Error);
            using (ZipArchive zip = ZipFile.OpenRead(output))
            {
                string sounds = Read(zip, "assets/minecraft/sounds.json");
                Check(sounds.IndexOf("block.dispenser.dispense", StringComparison.Ordinal) >= 0, "1.8 random.click not renamed: " + sounds);
                Check(sounds.IndexOf("block.grass.break", StringComparison.Ordinal) >= 0, "1.8 dig.grass not renamed: " + sounds);
                Check(sounds.IndexOf("block.note_block.pling", StringComparison.Ordinal) >= 0, "1.8 note.pling not renamed: " + sounds);
                Check(sounds.IndexOf("entity.zombie.ambient", StringComparison.Ordinal) >= 0, "1.8 mob.zombie.say not renamed: " + sounds);
                Check(sounds.IndexOf("custom.sound", StringComparison.Ordinal) >= 0, "custom sound event lost: " + sounds);
                Check(sounds.IndexOf("\"random.click\"", StringComparison.Ordinal) < 0, "old random.click remained: " + sounds);
            }
        }

        private static void TestBinaryIntegrity()
        {
            string source = Path.Combine(Work, "binary.zip");
            Delete(source);
            byte[] texture = new byte[] { 0, 1, 2, 3, 10, 13, 26, 127, 128, 200, 254, 255 };
            using (ZipArchive zip = ZipFile.Open(source, ZipArchiveMode.Create))
            {
                Write(zip, "pack.mcmeta", "{\"pack\":{\"pack_format\":3,\"description\":\"Binary Test\"}}");
                Write(zip, "assets/minecraft/textures/blocks/random.png", texture);
            }

            string output = Path.Combine(Work, "binary_to_1.21.8.zip");
            Delete(output);
            var options = new ConversionOptions();
            options.InputPath = source;
            options.OutputPath = output;
            options.Target = VersionCatalog.FindByFormat(64);
            options.SmartLayout = true;
            ConversionResult result = new PackConverter().Convert(options);
            Check(result.Success, "binary conversion failed: " + result.Error);

            using (ZipArchive zip = ZipFile.OpenRead(output))
            {
                ZipArchiveEntry entry = zip.GetEntry("assets/minecraft/textures/block/random.png");
                Check(entry != null, "binary texture missing after flattening");
                using (Stream stream = entry.Open())
                using (MemoryStream memory = new MemoryStream())
                {
                    stream.CopyTo(memory);
                    byte[] copied = memory.ToArray();
                    Check(copied.Length == texture.Length, "binary texture length changed");
                    for (int i = 0; i < texture.Length; i++)
                        Check(copied[i] == texture[i], "binary texture byte " + i + " changed");
                }
            }
        }

        private static void TestLegacy18Downgrade()
        {
            string source = Path.Combine(Work, "legacy18.zip");
            Delete(source);
            using (ZipArchive zip = ZipFile.Open(source, ZipArchiveMode.Create))
            {
                Write(zip, "pack.mcmeta", "{\"pack\":{\"min_format\":[75,0],\"max_format\":75,\"description\":\"1.8 downgrade\"}}");
                Write(zip, "assets/minecraft/blockstates/grass_block.json",
                    "{\"variants\":{\"snowy=false\":[{\"model\":\"block/grass_block\"},{\"model\":\"block/grass_block\",\"y\":90}],\"snowy=true\":{\"model\":\"block/grass_block_snow\"}}}");
                Write(zip, "assets/minecraft/models/block/grass_block.json",
                    "{\"parent\":\"block/block\",\"textures\":{\"particle\":\"block/dirt\",\"bottom\":\"block/dirt\",\"top\":\"block/grass_block_top\",\"side\":\"block/grass_block_side\",\"overlay\":\"block/grass_block_side_overlay\"},\"elements\":[]}");
                Write(zip, "assets/minecraft/models/block/grass_block_snow.json",
                    "{\"parent\":\"block/cube_bottom_top\",\"textures\":{\"top\":\"block/snow\",\"side\":\"block/grass_block_snow\",\"bottom\":\"block/dirt\"}}");
                Write(zip, "assets/minecraft/textures/block/grass_block_top.png", "grass-top");
                Write(zip, "assets/minecraft/textures/block/grass_block_side.png", "grass-side");
                Write(zip, "assets/minecraft/textures/block/grass_block_side_overlay.png", "overlay");
                Write(zip, "assets/minecraft/textures/block/water_still.png", GrayPng());
                Write(zip, "assets/minecraft/textures/block/water_flow.png", GrayPng());
                Write(zip, "assets/minecraft/textures/block/water_overlay.png", GrayPng());
                Write(zip, "assets/minecraft/blockstates/short_grass.json",
                    "{\"variants\":{\"\":{\"model\":\"block/short_grass\"}}}");
                Write(zip, "assets/minecraft/models/block/short_grass.json",
                    "{\"parent\":\"block/tinted_cross\",\"textures\":{\"cross\":\"block/short_grass\"}}");
                Write(zip, "assets/minecraft/textures/block/short_grass.png", "short-grass");
                Write(zip, "assets/minecraft/textures/entity/end_crystal/end_crystal.png", "crystal");
                Write(zip, "assets/minecraft/textures/entity/end_crystal/end_crystal.png.mcmeta", "{\"animation\":{\"frametime\":2}}");
            }

            string output = Path.Combine(Work, "legacy18_to_1.8.9.zip");
            Delete(output);
            var options = new ConversionOptions();
            options.InputPath = source;
            options.OutputPath = output;
            options.Target = VersionCatalog.FindByFormat(1);
            options.SmartLayout = true;
            ConversionResult result = new PackConverter().Convert(options);
            Check(result.Success, "1.8 downgrade failed: " + result.Error);

            using (ZipArchive zip = ZipFile.OpenRead(output))
            {
                string state = Read(zip, "assets/minecraft/blockstates/grass.json");
                Check(state.IndexOf("grass_normal", StringComparison.Ordinal) >= 0, "grass_normal model missing from state: " + state);
                Check(state.IndexOf("grass_block", StringComparison.Ordinal) < 0, "grass_block leaked into 1.8 state: " + state);
                Check(Has(zip, "assets/minecraft/models/block/grass_normal.json"), "grass_normal model missing");
                Check(Has(zip, "assets/minecraft/models/block/grass_snowed.json"), "grass_snowed model missing");
                Check(Has(zip, "assets/minecraft/textures/blocks/grass_top.png"), "grass_top path missing");
                Check(Has(zip, "assets/minecraft/textures/blocks/grass_side_overlay.png"), "grass overlay path missing");
                Check(Has(zip, "assets/minecraft/textures/blocks/water_still.png"), "water still path missing");
                Check(Has(zip, "assets/minecraft/textures/entity/endercrystal/endercrystal.png.mcmeta"), "1.8 entity animation mcmeta was not renamed with its texture");
                Check(Has(zip, "assets/minecraft/blockstates/tallgrass.json"), "tallgrass blockstate missing");
                Check(Has(zip, "assets/minecraft/models/block/tallgrass.json"), "tallgrass model missing");
                Check(Has(zip, "assets/minecraft/textures/blocks/tallgrass.png"), "tallgrass texture missing");
                string plant = Read(zip, "assets/minecraft/models/block/tallgrass.json");
                Check(plant.IndexOf("block/tinted_cross", StringComparison.Ordinal) >= 0, "tinted_cross parent missing: " + plant);
                Check(plant.IndexOf("blocks/tallgrass", StringComparison.Ordinal) >= 0, "tallgrass texture reference missing: " + plant);
                Check(Has(zip, "assets/minecraft/models/block/tinted_cross.json"), "tinted_cross model was not generated");
                string tintedCross = Read(zip, "assets/minecraft/models/block/tinted_cross.json");
                Check(tintedCross.IndexOf("\"tintindex\": 0", StringComparison.Ordinal) >= 0,
                    "generated tinted_cross has no tintindex: " + tintedCross);
                string plantState = Read(zip, "assets/minecraft/blockstates/tallgrass.json");
                Check(plantState.IndexOf("block/", StringComparison.Ordinal) < 0, "1.8 plant blockstate should not contain block/ prefix: " + plantState);

                byte[] water = ReadBytes(zip, "assets/minecraft/textures/blocks/water_still.png");
                using (Bitmap bitmap = new Bitmap(new MemoryStream(water)))
                {
                    Color pixel = bitmap.GetPixel(0, 0);
                    Check(pixel.B > pixel.R + 20, "water was not tinted for 1.8: " + pixel);
                    Check(pixel.A > 0, "water alpha lost");
                }
            }
        }

        private static byte[] GrayPng()
        {
            using (Bitmap bitmap = new Bitmap(16, 16, PixelFormat.Format32bppArgb))
            {
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                        bitmap.SetPixel(x, y, Color.FromArgb(180, 200, 200, 200));
                using (MemoryStream memory = new MemoryStream())
                {
                    bitmap.Save(memory, ImageFormat.Png);
                    return memory.ToArray();
                }
            }
        }

        private static byte[] ReadBytes(ZipArchive zip, string name)
        {
            ZipArchiveEntry entry = zip.GetEntry(name);
            if (entry == null) return new byte[0];
            using (Stream stream = entry.Open())
            using (MemoryStream memory = new MemoryStream())
            {
                stream.CopyTo(memory);
                return memory.ToArray();
            }
        }

        private static void TestModernMetadata()
        {
            string source = Path.Combine(Work, "legacy.zip");
            string output = Path.Combine(Work, "legacy_to_1.21.9.zip");
            Delete(output);
            var options = new ConversionOptions();
            options.InputPath = source;
            options.OutputPath = output;
            options.Target = VersionCatalog.FindByFormat(69);
            options.SmartLayout = true;
            ConversionResult result = new PackConverter().Convert(options);
            Check(result.Success, "modern metadata conversion failed: " + result.Error);
            using (ZipArchive zip = ZipFile.OpenRead(output))
            {
                Dictionary<string, object> metaObj = JsonUtil.ParseObject(Read(zip, "pack.mcmeta"));
                Dictionary<string, object> pack = (Dictionary<string, object>)metaObj["pack"];
                Check(!pack.ContainsKey("pack_format"), "pack_format should be removed for 1.21.9+");
                object[] min = pack["min_format"] as object[];
                Check(min != null && Convert.ToInt32(min[0]) == 69 && Convert.ToInt32(min[1]) == 0, "bad min_format");
                Check(JsonUtil.GetInt(pack, "max_format", -1) == 69, "bad max_format");
            }
        }

        private static void TestItemDefinitions()
        {
            string source = Path.Combine(Work, "modern.zip");
            CreateItemPack(source);
            string output = Path.Combine(Work, "modern_to_1.21.4.zip");
            Delete(output);
            var options = new ConversionOptions();
            options.InputPath = source;
            options.OutputPath = output;
            options.Target = VersionCatalog.FindByFormat(46);
            options.SmartLayout = true;
            options.GenerateItemDefinitions = true;
            ConversionResult result = new PackConverter().Convert(options);
            Check(result.Success, "item conversion failed: " + result.Error);
            Check(result.GeneratedFiles > 0, "expected generated item definitions");
            using (ZipArchive zip = ZipFile.OpenRead(output))
            {
                Check(Has(zip, "assets/minecraft/items/ruby.json"), "ruby item definition missing");
                Check(Has(zip, "assets/minecraft/items/plain.json"), "plain item definition missing");
                string ruby = Read(zip, "assets/minecraft/items/ruby.json");
                Check(ruby.IndexOf("range_dispatch", StringComparison.Ordinal) >= 0, "range_dispatch missing: " + ruby);
                Check(ruby.IndexOf("\"threshold\": 5", StringComparison.Ordinal) >= 0, "threshold 5 missing: " + ruby);
                Check(ruby.IndexOf("minecraft:item/ruby_5", StringComparison.Ordinal) >= 0, "override model missing: " + ruby);
                string plain = Read(zip, "assets/minecraft/items/plain.json");
                Check(plain.IndexOf("minecraft:item/plain", StringComparison.Ordinal) >= 0, "plain model missing: " + plain);
            }
        }

        private static void TestDowngrade()
        {
            string source = Path.Combine(Work, "modern.zip");
            string output = Path.Combine(Work, "modern_to_1.12.2.zip");
            Delete(output);
            var options = new ConversionOptions();
            options.InputPath = source;
            options.OutputPath = output;
            options.Target = VersionCatalog.FindByFormat(3);
            options.SmartLayout = true;
            ConversionResult result = new PackConverter().Convert(options);
            Check(result.Success, "downgrade failed: " + result.Error);
            Check(result.Warnings.Count > 0, "expected downgrade warning");
            using (ZipArchive zip = ZipFile.OpenRead(output))
            {
                Check(Has(zip, "assets/minecraft/textures/items/ruby.png"), "ruby texture not moved back");
                Check(Has(zip, "assets/minecraft/textures/items/plain.png"), "plain texture not moved back");
                Dictionary<string, object> metaObj = JsonUtil.ParseObject(Read(zip, "pack.mcmeta"));
                Dictionary<string, object> pack = (Dictionary<string, object>)metaObj["pack"];
                Check(JsonUtil.GetInt(pack, "pack_format", -1) == 3, "wrong downgrade format");
            }
        }

        private static void TestOverwrite()
        {
            string source = Path.Combine(Work, "legacy.zip");
            string output = Path.Combine(Work, "overwrite.zip");
            Delete(output);
            var first = new ConversionOptions();
            first.InputPath = source;
            first.OutputPath = output;
            first.Target = VersionCatalog.FindByFormat(64);
            Check(new PackConverter().Convert(first).Success, "first overwrite run failed");

            var second = new ConversionOptions();
            second.InputPath = source;
            second.OutputPath = output;
            second.Target = VersionCatalog.FindByFormat(32);
            second.Overwrite = true;
            ConversionResult result = new PackConverter().Convert(second);
            Check(result.Success, "overwrite run failed: " + result.Error);
            using (ZipArchive zip = ZipFile.OpenRead(output))
            {
                Dictionary<string, object> metaObj = JsonUtil.ParseObject(Read(zip, "pack.mcmeta"));
                Dictionary<string, object> pack = (Dictionary<string, object>)metaObj["pack"];
                Check(JsonUtil.GetInt(pack, "pack_format", -1) == 32, "overwrite did not replace output");
            }
        }

        private static void TestInvalidPack()
        {
            string source = Path.Combine(Work, "invalid.zip");
            Delete(source);
            using (ZipArchive zip = ZipFile.Open(source, ZipArchiveMode.Create))
                Write(zip, "readme.txt", "no pack here");
            var options = new ConversionOptions();
            options.InputPath = source;
            options.OutputPath = Path.Combine(Work, "invalid_out.zip");
            options.Target = VersionCatalog.Latest;
            ConversionResult result = new PackConverter().Convert(options);
            Check(!result.Success, "invalid pack unexpectedly succeeded");
            Check(result.Error != null && result.Error.IndexOf("pack.mcmeta", StringComparison.OrdinalIgnoreCase) >= 0,
                "invalid pack error should mention pack.mcmeta: " + result.Error);
        }

        private static void CreateLegacyPack(string path)
        {
            Delete(path);
            using (ZipArchive zip = ZipFile.Open(path, ZipArchiveMode.Create))
            {
                Write(zip, "pack.mcmeta", "{\n  \"pack\": {\n    \"pack_format\": 3,\n    \"description\": \"中文材质包测试\"\n  }\n}");
                Write(zip, "assets/minecraft/textures/blocks/grass_top.png", "fake-grass-top");
                Write(zip, "assets/minecraft/textures/blocks/stone.png", "fake-stone");
                Write(zip, "assets/minecraft/textures/blocks/tallgrass.png", "fake-tallgrass");
                Write(zip, "assets/minecraft/textures/items/apple_golden.png", "fake-apple");
                Write(zip, "assets/minecraft/textures/entity/endercrystal/endercrystal.png", "fake-crystal");
                Write(zip, "assets/minecraft/textures/entity/endercrystal/endercrystal.png.mcmeta", "{\"animation\":{\"frametime\":2}}");
                Write(zip, "assets/minecraft/models/block/custom.json",
                    "{\n  \"parent\": \"block/cube_all\",\n  \"textures\": {\n    \"all\": \"blocks/stone\"\n  }\n}");
                Write(zip, "assets/minecraft/models/block/tall_grass.json",
                    "{\n  \"parent\": \"block/cross\",\n  \"textures\": {\n    \"cross\": \"blocks/tallgrass\"\n  }\n}");
                Write(zip, "assets/minecraft/blockstates/tall_grass.json",
                    "{\n  \"variants\": {\n    \"normal\": { \"model\": \"block/tall_grass\" }\n  }\n}");
                Write(zip, "assets/minecraft/models/item/apple_golden.json",
                    "{\n  \"parent\": \"item/generated\",\n  \"textures\": { \"layer0\": \"items/apple_golden\" },\n  \"overrides\": [\n    { \"predicate\": { \"custom_model_data\": 1 }, \"model\": \"item/apple_golden_1\" }\n  ]\n}");
                Write(zip, "assets/minecraft/lang/en_US.lang", "container.inventory=Inventory\nitem.apple=苹果\n");
                Write(zip, "assets/minecraft/sounds.json", "{\"block.note.pling\":{\"category\":\"record\",\"sounds\":[\"note/pling\"]},\"entity.endermen.stare\":{\"sounds\":[\"mob/enderman/stare\"]},\"custom.keep\":{\"sounds\":[\"custom/sound\"]}}");
            }
        }

        private static void CreateItemPack(string path)
        {
            Delete(path);
            using (ZipArchive zip = ZipFile.Open(path, ZipArchiveMode.Create))
            {
                Write(zip, "pack.mcmeta", "{\n  \"pack\": {\n    \"pack_format\": 18,\n    \"description\": \"Item Test\"\n  }\n}");
                Write(zip, "assets/minecraft/textures/item/ruby.png", "fake-ruby");
                Write(zip, "assets/minecraft/textures/item/plain.png", "fake-plain");
                Write(zip, "assets/minecraft/models/item/ruby.json",
                    "{\n  \"parent\": \"item/generated\",\n  \"textures\": { \"layer0\": \"item/ruby\" },\n  \"overrides\": [\n    { \"predicate\": { \"custom_model_data\": 5 }, \"model\": \"item/ruby_5\" },\n    { \"predicate\": { \"custom_model_data\": 1 }, \"model\": \"item/ruby_1\" }\n  ]\n}");
                Write(zip, "assets/minecraft/models/item/plain.json",
                    "{\n  \"parent\": \"item/generated\",\n  \"textures\": { \"layer0\": \"item/plain\" }\n}");
            }
        }

        private static void Write(ZipArchive zip, string name, string text)
        {
            Write(zip, name, new UTF8Encoding(false).GetBytes(text));
        }

        private static void Write(ZipArchive zip, string name, byte[] bytes)
        {
            ZipArchiveEntry entry = zip.CreateEntry(name, CompressionLevel.Optimal);
            using (Stream stream = entry.Open())
            {
                stream.Write(bytes, 0, bytes.Length);
            }
        }

        private static bool Has(ZipArchive zip, string name)
        {
            return zip.GetEntry(name) != null;
        }

        private static string Read(ZipArchive zip, string name)
        {
            ZipArchiveEntry entry = zip.GetEntry(name);
            if (entry == null) return "";
            using (Stream stream = entry.Open())
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                return reader.ReadToEnd();
        }

        private static string Sha256(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
                return Convert.ToBase64String(sha.ComputeHash(stream));
        }

        private static void Delete(string path)
        {
            if (File.Exists(path)) File.Delete(path);
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }
    }
}
