using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace IdleFactory.Editor
{
    /// <summary>
    /// F007 T615 (ARCH-1, ARCH-2, QA-3): the editor side of the release isolation check. Two parts, both inert unless an environment variable names an output file:
    /// <list type="bullet">
    /// <item><see cref="ShaderVariantCounter"/> logs, per shader snippet, the variant count that Unity hands to the compiler after its own stripping
    /// (<c>F007_SHADER_LOG</c>; the method of the F004 B1 baseline, <c>specs/004-visual-identity/reviews/baselines.md</c>).</item>
    /// <item><see cref="DumpLatest"/> writes the latest <see cref="BuildReport"/> as JSON (<c>F007_REPORT_OUT</c>): every packed asset by source path, GUID and type
    /// (<c>BuildReport.packedAssets</c>), plus the summed variant count of the shader log. <c>scripts/check-release-build.ps1 -BuildReport</c> reads that file.</item>
    /// </list>
    /// Run it after a build: <c>Unity -batchmode -quit -projectPath . -executeMethod IdleFactory.Editor.F007BuildReportExport.DumpLatest</c>. The build must have been made
    /// with the same <c>F007_SHADER_LOG</c> (deleted before the build) for the variant count to be present.
    /// </summary>
    public static class F007BuildReportExport
    {
        public const string ShaderLogVariable = "F007_SHADER_LOG";
        public const string ReportOutVariable = "F007_REPORT_OUT";

        [Serializable]
        public sealed class PackedItem
        {
            public string path;
            public string guid;
            public string type;
            public ulong packedSize;
        }

        [Serializable]
        public sealed class ReportDump
        {
            public int schema = 1;
            public string platform;
            public string result;
            public string options;
            public bool development;
            public string outputPath;
            public int variantCount = -1;
            public int shaderCount = -1;
            public List<string> variantsByPlatform = new List<string>();
            public List<PackedItem> packed = new List<PackedItem>();
        }

        public static void DumpLatest()
        {
            var output = Environment.GetEnvironmentVariable(ReportOutVariable);
            if (string.IsNullOrEmpty(output))
            {
                throw new InvalidOperationException(ReportOutVariable + " is not set");
            }

            var report = BuildReport.GetLatestReport();
            if (report == null)
            {
                throw new InvalidOperationException("no build report: Library/LastBuild.buildreport is missing");
            }

            var summary = report.summary;
            var dump = new ReportDump
            {
                platform = summary.platform.ToString(),
                result = summary.result.ToString(),
                options = summary.options.ToString(),
                development = (summary.options & BuildOptions.Development) != 0,
                outputPath = summary.outputPath,
            };
            foreach (var packedAsset in report.packedAssets)
            {
                foreach (var content in packedAsset.contents)
                {
                    dump.packed.Add(new PackedItem
                    {
                        path = (content.sourceAssetPath ?? string.Empty).Replace('\\', '/'),
                        guid = content.sourceAssetGUID.ToString(),
                        type = content.type == null ? "?" : content.type.Name,
                        packedSize = content.packedSize,
                    });
                }
            }

            var log = Environment.GetEnvironmentVariable(ShaderLogVariable);
            if (!string.IsNullOrEmpty(log) && File.Exists(log))
            {
                // Vertex rows only: one row per snippet and stage, so each variant is counted once (the F004 B1 method).
                var rows = File.ReadAllLines(log).Select(line => line.Split('\t')).Where(f => f.Length >= 4 && f[2] == ShaderType.Vertex.ToString()).ToArray();
                dump.variantCount = rows.Sum(f => int.Parse(f[3], CultureInfo.InvariantCulture));
                dump.shaderCount = rows.Select(f => f[0]).Distinct(StringComparer.Ordinal).Count();

                // Column 5 of a row: "<compiler platform>=<variants>;..." (one entry per graphics API the build compiles for).
                var byPlatform = new SortedDictionary<string, int>(StringComparer.Ordinal);
                foreach (var row in rows.Where(f => f.Length >= 5))
                {
                    foreach (var part in row[4].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        var pair = part.Split('=');
                        byPlatform[pair[0]] = (byPlatform.TryGetValue(pair[0], out var sum) ? sum : 0) + int.Parse(pair[1], CultureInfo.InvariantCulture);
                    }
                }

                dump.variantsByPlatform = byPlatform.Select(pair => pair.Key + "=" + pair.Value.ToString(CultureInfo.InvariantCulture)).ToList();
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            File.WriteAllText(output, JsonUtility.ToJson(dump, true));
            Debug.Log("[F007BuildReport] " + dump.packed.Count + " packed items, variants " + dump.variantCount + ", written to " + output);
        }
    }

    /// <summary>Appends <c>shader, pass type, shader type, variant count</c> per snippet to <c>F007_SHADER_LOG</c>. Does nothing when the variable is not set.</summary>
    public sealed class ShaderVariantCounter : IPreprocessShaders
    {
        public int callbackOrder => int.MaxValue;

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            var path = Environment.GetEnvironmentVariable(F007BuildReportExport.ShaderLogVariable);
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            var perPlatform = string.Join(";", data.GroupBy(d => d.shaderCompilerPlatform.ToString()).OrderBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => g.Key + "=" + g.Count().ToString(CultureInfo.InvariantCulture)));
            File.AppendAllText(path, string.Format(CultureInfo.InvariantCulture, "{0}\t{1}\t{2}\t{3}\t{4}\n", shader.name, snippet.passType, snippet.shaderType, data.Count, perPlatform));
        }
    }
}
