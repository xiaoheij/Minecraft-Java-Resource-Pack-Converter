using System;

namespace MCResourcePackConverter
{
    /// <summary>
    /// 26.3 ports for the legacy 1.20.1 custom entity/particle shaders used by
    /// visual-effect weapon packs. The original texture-alpha markers and the
    /// starfield/glow math are preserved; only the host shader interface is
    /// adapted to ShaderC, layout locations and OIT.
    /// </summary>
    internal static class LegacyEffectShaders
    {
		public const string EntityVertex = @"#version 330
#extension GL_ARB_separate_shader_objects : require

#if defined(PER_FACE_LIGHTING) || !defined(NO_CARDINAL_LIGHTING)
#include <minecraft:light.glsl>
#endif
#include <minecraft:fog.glsl>
#include <minecraft:dynamictransforms.glsl>
#include <minecraft:projection.glsl>
#include <minecraft:sample_lightmap.glsl>

layout(location = 0) in vec3 Position;
layout(location = 1) in vec4 Color;
layout(location = 2) in vec2 UV0;
layout(location = 3) in ivec2 UV1;
layout(location = 4) in ivec2 UV2;
layout(location = 5) in vec3 Normal;

#if !defined(NO_OVERLAY) && !defined(OIT_ALPHA_ONLY)
uniform sampler2D Sampler1;
#endif
#if !defined(EMISSIVE) && !defined(OIT_ALPHA_ONLY)
uniform sampler2D Sampler2;
#endif

layout(location = 0) out float sphericalVertexDistance;
layout(location = 1) out float cylindricalVertexDistance;
layout(location = 2) out vec4 vertexColor;
layout(location = 4) out vec4 lightMapColor;
layout(location = 5) out vec4 overlayColor;
layout(location = 6) out vec2 texCoord0;
layout(location = 8) out vec4 texProj0;

void main() {
    gl_Position = ProjMat * ModelViewMat * vec4(Position, 1.0);
    sphericalVertexDistance = fog_spherical_distance(Position);
    cylindricalVertexDistance = fog_cylindrical_distance(Position);
#ifdef NO_CARDINAL_LIGHTING
    vertexColor = Color;
#else
    vertexColor = minecraft_mix_light(Light0_Direction, Light1_Direction, Normal, Color);
#endif
#if !defined(EMISSIVE) && !defined(OIT_ALPHA_ONLY)
    lightMapColor = sample_lightmap(Sampler2, UV2);
#else
    lightMapColor = vec4(1.0);
#endif
#if !defined(NO_OVERLAY) && !defined(OIT_ALPHA_ONLY)
    overlayColor = texelFetch(Sampler1, UV1, 0);
#else
    overlayColor = vec4(1.0);
#endif
    texCoord0 = UV0;
#ifdef APPLY_TEXTURE_MATRIX
    texCoord0 = (TextureMat * vec4(UV0, 0.0, 1.0)).xy;
#endif
    texProj0 = projection_from_position(gl_Position);
}
";
		public const string EntityFragment = @"#version 330
#extension GL_ARB_separate_shader_objects : require

#include <minecraft:globals.glsl>
#include <minecraft:fog.glsl>
#include <minecraft:dynamictransforms.glsl>
#include <minecraft:oit.glsl>

uniform sampler2D Sampler0;

layout(location = 0) in float sphericalVertexDistance;
layout(location = 1) in float cylindricalVertexDistance;
layout(location = 2) in vec4 vertexColor;
layout(location = 4) in vec4 lightMapColor;
layout(location = 5) in vec4 overlayColor;
layout(location = 6) in vec2 texCoord0;
layout(location = 8) in vec4 texProj0;

#ifndef OIT_ALPHA_ONLY
layout(location = 0) out vec4 fragColor;
#endif

float hash(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

vec4 calculateFinalColor(vec4 color) {
#ifndef NO_OVERLAY
    color.rgb = mix(overlayColor.rgb, color.rgb, overlayColor.a);
#endif
#ifndef EMISSIVE
    color *= lightMapColor;
#endif
#ifdef OIT_ACCUMULATE
    color = sampleColorForAccumulation(color);
    vec4 fogColor = vec4(FogColor.rgb * color.a, FogColor.a);
#else
    vec4 fogColor = FogColor;
#endif
    return apply_fog(color, sphericalVertexDistance, cylindricalVertexDistance, FogEnvironmentalStart, FogEnvironmentalEnd, FogRenderDistanceStart, FogRenderDistanceEnd, fogColor);
}

vec4 legacyFinalColor(vec4 color) {
#ifdef OIT_ACCUMULATE
    color = sampleColorForAccumulation(color);
    vec4 fogColor = vec4(FogColor.rgb * color.a, FogColor.a);
#else
    vec4 fogColor = FogColor;
#endif
    return apply_fog(color, sphericalVertexDistance, cylindricalVertexDistance, FogEnvironmentalStart, FogEnvironmentalEnd, FogRenderDistanceStart, FogRenderDistanceEnd, fogColor);
}

void main() {
    ivec4 ich = ivec4(round(texelFetch(Sampler0, ivec2(texCoord0 * textureSize(Sampler0, 0)), 0) * 255.0));
    vec4 texColor = texture(Sampler0, texCoord0);
    vec4 color;
    bool custom = false;
    if (ich.a == 254) {
        const float STAR_SCROLL = 15.0;
        const float STAR_DENSITY = 64.0;
        vec2 screenUV = texProj0.xy / texProj0.w;
        vec3 starColor = vec3(0.0);
        float spatialPhase = texCoord0.x * 3.7 + texCoord0.y * 5.3;
        for (int i = 0; i < 3; i++) {
            float depth = 0.35 + float(i) * 0.3;
            vec2 scroll = vec2(GameTime * STAR_SCROLL * depth + spatialPhase * 0.12, GameTime * STAR_SCROLL * 0.7 * depth - spatialPhase * 0.08);
            vec2 layerUV = screenUV / depth + scroll;
            vec2 grid = floor(layerUV * STAR_DENSITY);
            float star = hash(grid + float(i) * 73.0);
            float brightness = smoothstep(0.8, 1.0, star);
            vec3 tint;
            if (i == 1) {
                float starHue = hash(grid + float(i) * 73.0 + 0.5);
                float hue = fract(starHue + GameTime * (0.03 + depth * 0.12));
                hue = hue * 0.3 + 0.55;
                float r = sin(hue * 6.28318) * 0.5 + 0.6;
                float g = sin((hue + 0.33333) * 6.28318) * 0.5 + 0.6;
                float b = sin((hue + 0.66667) * 6.28318) * 0.5 + 0.6;
                tint = vec3(r, g, b);
            } else {
                tint = vec3(0.35 + depth * 0.35, 0.45 + depth * 0.3, 0.7 + depth * 0.3);
            }
            starColor += tint * brightness * (0.4 + depth * 0.5);
        }
        color = vec4(starColor, 1.0);
        custom = true;
    } else if (ich.a >= 100 && ich.a <= 230) {
        color = texColor * ColorModulator;
        custom = true;
    } else if (ich.a == 253) {
        const float FLICKER_SPEED = 2000.0;
        const float DARK_LEVEL = 0.05;
        const float BRIGHT_LEVEL = 0.3;
        float wave = sin(GameTime * FLICKER_SPEED + texCoord0.x * 20.0 + texCoord0.y * 17.0) * 0.5 + 0.5;
        float flicker = mix(DARK_LEVEL, BRIGHT_LEVEL, wave);
        vec4 baseColor = texColor * vertexColor * ColorModulator;
        vec3 darkRGB = baseColor.rgb * flicker;
        const float GLOW_WIDTH = 5.0;
        vec2 dx = dFdx(texCoord0);
        vec2 dy = dFdy(texCoord0);
        float pxSize = max(length(dx), length(dy));
        float radius = pxSize * GLOW_WIDTH;
        float n = texture(Sampler0, texCoord0 + vec2(0.0, radius)).a;
        float s = texture(Sampler0, texCoord0 + vec2(0.0, -radius)).a;
        float e = texture(Sampler0, texCoord0 + vec2(radius, 0.0)).a;
        float w = texture(Sampler0, texCoord0 + vec2(-radius, 0.0)).a;
        float minNeighbor = min(min(n, s), min(e, w));
        float edgeFactor = 1.0 - smoothstep(0.0, 0.5, minNeighbor);
        vec3 glowColor = vec3(0.35, 0.15, 0.85) * 1.3;
        color = vec4(mix(darkRGB, glowColor, edgeFactor), mix(baseColor.a, 0.45, edgeFactor));
        custom = true;
    } else {
        color = texColor * vertexColor * ColorModulator;
    }
    if (color.a < 0.1) discard;
#ifdef OIT_ALPHA_ONLY
    executeAlphaOnlyPhase(gl_FragCoord.z, color.a);
#else
    if (custom) fragColor = legacyFinalColor(color);
    else fragColor = calculateFinalColor(color);
#endif
}
";
		public const string ParticleVertex = @"#version 330
#extension GL_ARB_separate_shader_objects : require

#include <minecraft:fog.glsl>
#include <minecraft:dynamictransforms.glsl>
#include <minecraft:projection.glsl>
#include <minecraft:sample_lightmap.glsl>

layout(location = 0) in vec3 Position;
layout(location = 1) in vec2 UV0;
layout(location = 2) in vec4 Color;
layout(location = 3) in ivec2 UV2;

uniform sampler2D Sampler2;

layout(location = 0) out float sphericalVertexDistance;
layout(location = 1) out float cylindricalVertexDistance;
layout(location = 2) out vec2 texCoord0;
layout(location = 3) out vec4 vertexColor;

void main() {
    gl_Position = ProjMat * ModelViewMat * vec4(Position, 1.0);
    sphericalVertexDistance = fog_spherical_distance(Position);
    cylindricalVertexDistance = fog_cylindrical_distance(Position);
    texCoord0 = UV0;
    vertexColor = Color * sample_lightmap(Sampler2, UV2);
}
";
		public const string ParticleFragment = @"#version 330
#extension GL_ARB_separate_shader_objects : require

#include <minecraft:globals.glsl>
#include <minecraft:fog.glsl>
#include <minecraft:dynamictransforms.glsl>
#include <minecraft:oit.glsl>

uniform sampler2D Sampler0;

layout(location = 0) in float sphericalVertexDistance;
layout(location = 1) in float cylindricalVertexDistance;
layout(location = 2) in vec2 texCoord0;
layout(location = 3) in vec4 vertexColor;

#ifndef OIT_ALPHA_ONLY
layout(location = 0) out vec4 fragColor;
#endif

vec4 calculateFinalColor(vec4 color) {
#ifdef OIT_ACCUMULATE
    color = sampleColorForAccumulation(color);
    vec4 fogColor = vec4(FogColor.rgb * color.a, FogColor.a);
#else
    vec4 fogColor = FogColor;
#endif
    return apply_fog(color, sphericalVertexDistance, cylindricalVertexDistance, FogEnvironmentalStart, FogEnvironmentalEnd, FogRenderDistanceStart, FogRenderDistanceEnd, fogColor);
}

void main() {
    ivec4 ich = ivec4(round(texelFetch(Sampler0, ivec2(texCoord0 * textureSize(Sampler0, 0)), 0) * 255.0));
    vec4 texColor = texture(Sampler0, texCoord0);
    vec4 color = texColor * ColorModulator;
    if (ich.a == 250) {
        float fxTime = fract(GameTime) * 1200.0;
        float wave = sin(fxTime * 6.28318530718 * 3.0) * 0.5 + 0.5;
        color.rgb *= mix(vec3(0.0), vec3(0.25, 0.0, 0.35), wave);
    } else {
        color *= vertexColor;
    }
    if (color.a < 0.1) discard;
#ifdef OIT_ALPHA_ONLY
    executeAlphaOnlyPhase(gl_FragCoord.z, color.a);
#else
    fragColor = calculateFinalColor(color);
#endif
}
";

		public const string ItemVertex = @"#version 330
#extension GL_ARB_separate_shader_objects : require

#include <minecraft:light.glsl>
#include <minecraft:fog.glsl>
#include <minecraft:dynamictransforms.glsl>
#include <minecraft:projection.glsl>
#include <minecraft:sample_lightmap.glsl>

layout(location = 0) in vec3 Position;
layout(location = 1) in vec4 Color;
layout(location = 2) in vec2 UV0;
layout(location = 3) in ivec2 UV1;
layout(location = 4) in ivec2 UV2;
layout(location = 6) in vec3 Normal;

#ifdef GLINT
layout(location = 6) out vec2 texCoordGlint;
#endif
#ifndef OIT_ALPHA_ONLY
uniform sampler2D Sampler1;
uniform sampler2D Sampler2;
layout(location = 0) out float sphericalVertexDistance;
layout(location = 1) out float cylindricalVertexDistance;
layout(location = 3) out vec4 lightMapColor;
layout(location = 4) out vec4 overlayColor;
#endif
layout(location = 2) out vec4 vertexColor;
layout(location = 5) out vec2 texCoord0;
layout(location = 7) out vec4 texProj0;

void main() {
    gl_Position = ProjMat * ModelViewMat * vec4(Position, 1.0);
#ifndef OIT_ALPHA_ONLY
    sphericalVertexDistance = fog_spherical_distance(Position);
    cylindricalVertexDistance = fog_cylindrical_distance(Position);
#endif
    vertexColor = minecraft_mix_light(Light0_Direction, Light1_Direction, Normal, Color);
#ifndef OIT_ALPHA_ONLY
    lightMapColor = sample_lightmap(Sampler2, UV2);
    overlayColor = texelFetch(Sampler1, UV1, 0);
#endif
    texCoord0 = UV0;
#ifdef GLINT
    texCoordGlint = (TextureMat * vec4(UV0, 0.0, 1.0)).xy;
#endif
    texProj0 = projection_from_position(gl_Position);
}
";
		public const string ItemFragment = @"#version 330
#extension GL_ARB_separate_shader_objects : require

#include <minecraft:globals.glsl>
#include <minecraft:fog.glsl>
#include <minecraft:dynamictransforms.glsl>
#include <minecraft:oit.glsl>

uniform sampler2D Sampler0;

#ifndef OIT_ALPHA_ONLY
layout(location = 0) in float sphericalVertexDistance;
layout(location = 1) in float cylindricalVertexDistance;
layout(location = 3) in vec4 lightMapColor;
layout(location = 4) in vec4 overlayColor;
#endif
layout(location = 2) in vec4 vertexColor;
layout(location = 5) in vec2 texCoord0;
layout(location = 7) in vec4 texProj0;

#ifndef OIT_ALPHA_ONLY
layout(location = 0) out vec4 fragColor;
#endif

float hash(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

#ifndef OIT_ALPHA_ONLY
vec4 calculateFinalColor(vec4 color) {
    color.rgb = mix(overlayColor.rgb, color.rgb, overlayColor.a);
    color *= lightMapColor;
#ifdef OIT_ACCUMULATE
    color = sampleColorForAccumulation(color);
    vec4 fogColor = vec4(FogColor.rgb * color.a, FogColor.a);
#else
    vec4 fogColor = FogColor;
#endif
    return apply_fog(color, sphericalVertexDistance, cylindricalVertexDistance, FogEnvironmentalStart, FogEnvironmentalEnd, FogRenderDistanceStart, FogRenderDistanceEnd, fogColor);
}

vec4 legacyFinalColor(vec4 color) {
#ifdef OIT_ACCUMULATE
    color = sampleColorForAccumulation(color);
    vec4 fogColor = vec4(FogColor.rgb * color.a, FogColor.a);
#else
    vec4 fogColor = FogColor;
#endif
    return apply_fog(color, sphericalVertexDistance, cylindricalVertexDistance, FogEnvironmentalStart, FogEnvironmentalEnd, FogRenderDistanceStart, FogRenderDistanceEnd, fogColor);
}
#endif

void main() {
    ivec4 ich = ivec4(round(texelFetch(Sampler0, ivec2(texCoord0 * textureSize(Sampler0, 0)), 0) * 255.0));
    vec4 texColor = texture(Sampler0, texCoord0);
    vec4 color;
    bool custom = false;
    if (ich.a == 254) {
        const float STAR_SCROLL = 15.0;
        const float STAR_DENSITY = 64.0;
        vec2 screenUV = texProj0.xy / texProj0.w;
        vec3 starColor = vec3(0.0);
        float spatialPhase = texCoord0.x * 3.7 + texCoord0.y * 5.3;
        for (int i = 0; i < 3; i++) {
            float depth = 0.35 + float(i) * 0.3;
            vec2 scroll = vec2(GameTime * STAR_SCROLL * depth + spatialPhase * 0.12, GameTime * STAR_SCROLL * 0.7 * depth - spatialPhase * 0.08);
            vec2 layerUV = screenUV / depth + scroll;
            vec2 grid = floor(layerUV * STAR_DENSITY);
            float star = hash(grid + float(i) * 73.0);
            float brightness = smoothstep(0.8, 1.0, star);
            vec3 tint;
            if (i == 1) {
                float starHue = hash(grid + float(i) * 73.0 + 0.5);
                float hue = fract(starHue + GameTime * (0.03 + depth * 0.12));
                hue = hue * 0.3 + 0.55;
                float r = sin(hue * 6.28318) * 0.5 + 0.6;
                float g = sin((hue + 0.33333) * 6.28318) * 0.5 + 0.6;
                float b = sin((hue + 0.66667) * 6.28318) * 0.5 + 0.6;
                tint = vec3(r, g, b);
            } else {
                tint = vec3(0.35 + depth * 0.35, 0.45 + depth * 0.3, 0.7 + depth * 0.3);
            }
            starColor += tint * brightness * (0.4 + depth * 0.5);
        }
        color = vec4(starColor, 1.0);
        custom = true;
    } else if (ich.a >= 100 && ich.a <= 230) {
        color = texColor * ColorModulator;
        custom = true;
    } else if (ich.a == 253) {
        const float FLICKER_SPEED = 2000.0;
        const float DARK_LEVEL = 0.05;
        const float BRIGHT_LEVEL = 0.3;
        float wave = sin(GameTime * FLICKER_SPEED + texCoord0.x * 20.0 + texCoord0.y * 17.0) * 0.5 + 0.5;
        float flicker = mix(DARK_LEVEL, BRIGHT_LEVEL, wave);
        vec4 baseColor = texColor * vertexColor * ColorModulator;
        vec3 darkRGB = baseColor.rgb * flicker;
        const float GLOW_WIDTH = 5.0;
        vec2 dx = dFdx(texCoord0);
        vec2 dy = dFdy(texCoord0);
        float pxSize = max(length(dx), length(dy));
        float radius = pxSize * GLOW_WIDTH;
        float n = texture(Sampler0, texCoord0 + vec2(0.0, radius)).a;
        float s = texture(Sampler0, texCoord0 + vec2(0.0, -radius)).a;
        float e = texture(Sampler0, texCoord0 + vec2(radius, 0.0)).a;
        float w = texture(Sampler0, texCoord0 + vec2(-radius, 0.0)).a;
        float minNeighbor = min(min(n, s), min(e, w));
        float edgeFactor = 1.0 - smoothstep(0.0, 0.5, minNeighbor);
        vec3 glowColor = vec3(0.35, 0.15, 0.85) * 1.3;
        color = vec4(mix(darkRGB, glowColor, edgeFactor), mix(baseColor.a, 0.45, edgeFactor));
        custom = true;
    } else {
        color = texColor * vertexColor * ColorModulator;
    }
    if (color.a < 0.1) discard;
#ifdef OIT_ALPHA_ONLY
    executeAlphaOnlyPhase(gl_FragCoord.z, color.a);
#else
    if (custom) fragColor = legacyFinalColor(color);
    else fragColor = calculateFinalColor(color);
#endif
}
";

        public static bool IsStarEntity(string text)
        {
            return !String.IsNullOrEmpty(text) && text.IndexOf("STAR_SCROLL", StringComparison.Ordinal) >= 0 &&
                   text.IndexOf("GLOW_WIDTH", StringComparison.Ordinal) >= 0 &&
                   text.IndexOf("ich.a == 254", StringComparison.Ordinal) >= 0;
        }

        public static bool IsStarParticle(string text)
        {
            return !String.IsNullOrEmpty(text) && text.IndexOf("ich.a == 250", StringComparison.Ordinal) >= 0 &&
                   text.IndexOf("fxTime", StringComparison.Ordinal) >= 0;
        }
    }
}
