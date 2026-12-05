using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;

namespace VirtualDJPerformanceOptimizer
{
    public sealed class VdjPerformanceProfile
    {
        public string Name { get; set; } = "En Vivo / Cero Picos";
        public int AssignedThreads { get; set; } = 6;
        public string PriorityName { get; set; } = "AboveNormal";

        public string StemsRealtimeSeparation { get; set; } = "Prepared";
        public string StemsGPU { get; set; } = "Automatic";
        public string StemsSavedStems { get; set; } = "Manual";
        public bool StemsFixDontUseGpu { get; set; } = false;
        public bool StemsFixLowerPriority { get; set; } = true;
        public bool StemsFixReducedQuality { get; set; } = true;
        public string PitchQuality { get; set; } = "1";
        public string ScratchFilterQuality { get; set; } = "14";
        public bool UltraLatency { get; set; } = false;

        public string SongLoadPriority { get; set; } = "idle";
        public int MaxPreloadLength { get; set; } = 10;
        public int MaxStemLength { get; set; } = 8;
        public string SkinUseLowPowerGPU { get; set; } = "Low Power";
        public string SkinFPS { get; set; } = "30";
        public string CoverDownload { get; set; } = "no";
        public bool GetTagsAuto { get; set; } = false;
        public bool AnalyzeSongsOnView { get; set; } = false;
        public bool ExperimentalFasterStartup { get; set; } = true;
    }

    public static class VdjConfigEngine
    {
        public static string GetDefaultSettingsXmlPath()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(localAppData, "VirtualDJ", "settings.xml");
        }

        public static VdjPerformanceProfile CreatePresetLive(int totalThreads) => new()
        {
            Name = "En Vivo / Cero Picos",
            AssignedThreads = Math.Max(2, (int)Math.Round(totalThreads * 0.25)),
            PriorityName = "AboveNormal",
            StemsRealtimeSeparation = "Prepared",
            StemsGPU = "Automatic",
            StemsSavedStems = "Manual",
            StemsFixDontUseGpu = false,
            StemsFixLowerPriority = true,
            StemsFixReducedQuality = true,
            PitchQuality = "1",
            ScratchFilterQuality = "14",
            UltraLatency = false,
            SongLoadPriority = "idle",
            MaxPreloadLength = 10,
            MaxStemLength = 8,
            SkinUseLowPowerGPU = "Low Power",
            SkinFPS = "30",
            CoverDownload = "no",
            GetTagsAuto = false,
            AnalyzeSongsOnView = false,
            ExperimentalFasterStartup = true
        };

        public static VdjPerformanceProfile CreatePresetBalanced(int totalThreads) => new()
        {
            Name = "Equilibrado / Stream",
            AssignedThreads = Math.Max(4, (int)Math.Round(totalThreads * 0.50)),
            PriorityName = "Normal",
            StemsRealtimeSeparation = "Automatic",
            StemsGPU = "Automatic",
            StemsSavedStems = "Manual",
            StemsFixDontUseGpu = false,
            StemsFixLowerPriority = true,
            StemsFixReducedQuality = false,
            PitchQuality = "2",
            ScratchFilterQuality = "20",
            UltraLatency = false,
            SongLoadPriority = "low",
            MaxPreloadLength = 20,
            MaxStemLength = 15,
            SkinUseLowPowerGPU = "Automatic",
            SkinFPS = "30",
            CoverDownload = "no",
            GetTagsAuto = false,
            AnalyzeSongsOnView = false,
            ExperimentalFasterStartup = true
        };

        public static VdjPerformanceProfile CreatePresetBatch(int totalThreads) => new()
        {
            Name = "Preparación Batch",
            AssignedThreads = Math.Max(4, (int)Math.Round(totalThreads * 0.75)),
            PriorityName = "BelowNormal",
            StemsRealtimeSeparation = "Automatic",
            StemsGPU = "Automatic",
            StemsSavedStems = "Automatic",
            StemsFixDontUseGpu = false,
            StemsFixLowerPriority = false,
            StemsFixReducedQuality = false,
            PitchQuality = "2",
            ScratchFilterQuality = "14",
            UltraLatency = false,
            SongLoadPriority = "normal",
            MaxPreloadLength = 30,
            MaxStemLength = 30,
            SkinUseLowPowerGPU = "Low Power",
            SkinFPS = "30",
            CoverDownload = "yes",
            GetTagsAuto = true,
            AnalyzeSongsOnView = true,
            ExperimentalFasterStartup = true
        };

        public static VdjPerformanceProfile CreatePresetMaxQuality(int totalThreads) => new()
        {
            Name = "Calidad Máxima",
            AssignedThreads = Math.Max(2, totalThreads),
            PriorityName = "AboveNormal",
            StemsRealtimeSeparation = "Automatic",
            StemsGPU = "Automatic",
            StemsSavedStems = "Automatic",
            StemsFixDontUseGpu = false,
            StemsFixLowerPriority = false,
            StemsFixReducedQuality = false,
            PitchQuality = "4",
            ScratchFilterQuality = "32",
            UltraLatency = false,
            SongLoadPriority = "normal",
            MaxPreloadLength = 60,
            MaxStemLength = 60,
            SkinUseLowPowerGPU = "High Power",
            SkinFPS = "60",
            CoverDownload = "yes",
            GetTagsAuto = true,
            AnalyzeSongsOnView = false,
            ExperimentalFasterStartup = true
        };

        public static VdjPerformanceProfile LoadFromXml(string xmlPath, int totalThreads)
        {
            var profile = CreatePresetLive(totalThreads);
            if (!File.Exists(xmlPath))
                return profile;

            XDocument doc = XDocument.Load(xmlPath);
            XElement? root = doc.Root;
            if (root == null)
                return profile;

            XElement? perf = root.Element("performance");
            XElement? tags = root.Element("tags");

            if (perf != null)
            {
                profile.StemsRealtimeSeparation = GetVal(perf, "stemsRealtimeSeparation", profile.StemsRealtimeSeparation);
                profile.StemsGPU = GetVal(perf, "stemsGPU", profile.StemsGPU);
                profile.StemsSavedStems = GetVal(perf, "stemsSavedStems", profile.StemsSavedStems);

                string stemsFix = GetVal(perf, "stemsFix", "Lower priority, Prepare with reduced quality");
                profile.StemsFixDontUseGpu = stemsFix.Contains("Don't use GPU", StringComparison.OrdinalIgnoreCase);
                profile.StemsFixLowerPriority = stemsFix.Contains("Lower priority", StringComparison.OrdinalIgnoreCase);
                profile.StemsFixReducedQuality = stemsFix.Contains("Prepare with reduced quality", StringComparison.OrdinalIgnoreCase);

                profile.PitchQuality = GetVal(perf, "pitchQuality", profile.PitchQuality);
                profile.ScratchFilterQuality = GetVal(perf, "scratchFilterQuality", profile.ScratchFilterQuality);
                profile.UltraLatency = GetVal(perf, "ultraLatency", "no").Equals("yes", StringComparison.OrdinalIgnoreCase);

                profile.SongLoadPriority = GetVal(perf, "songLoadPriority", profile.SongLoadPriority);
                if (int.TryParse(GetVal(perf, "maxPreloadLength", "10"), out int preload))
                    profile.MaxPreloadLength = preload;
                if (int.TryParse(GetVal(perf, "maxStemLength", "8"), out int stemLen))
                    profile.MaxStemLength = stemLen;

                profile.SkinUseLowPowerGPU = GetVal(perf, "skinUseLowPowerGPU", profile.SkinUseLowPowerGPU);
                profile.SkinFPS = GetVal(perf, "skinFPS", profile.SkinFPS);
                profile.AnalyzeSongsOnView = GetVal(perf, "analyzeSongsOnView", "no").Equals("yes", StringComparison.OrdinalIgnoreCase);
                profile.ExperimentalFasterStartup = GetVal(perf, "experimentalFasterStartup", "yes").Equals("yes", StringComparison.OrdinalIgnoreCase);
            }

            if (tags != null)
            {
                profile.CoverDownload = GetVal(tags, "coverDownload", profile.CoverDownload);
                profile.GetTagsAuto = GetVal(tags, "getTagsAuto", "no").Equals("yes", StringComparison.OrdinalIgnoreCase);
            }

            return profile;
        }

        public static string SaveToXmlWithBackup(string xmlPath, VdjPerformanceProfile profile)
        {
            if (!File.Exists(xmlPath))
                throw new FileNotFoundException($"settings.xml was not found at: {xmlPath}");

            string dir = Path.GetDirectoryName(xmlPath) ?? ".";
            string backupName = $"settings_backup_{DateTime.Now:yyyyMMdd_HHmmss}.xml";
            string backupPath = Path.Combine(dir, backupName);
            File.Copy(xmlPath, backupPath, overwrite: true);

            XDocument doc = XDocument.Load(xmlPath, LoadOptions.PreserveWhitespace);
            XElement root = doc.Root ?? throw new InvalidOperationException("The settings.xml file does not contain a valid root element.");

            XElement perf = GetOrCreateSection(root, "performance");
            XElement tags = GetOrCreateSection(root, "tags");

            var fixParts = new List<string>();
            if (profile.StemsFixDontUseGpu) fixParts.Add("Don't use GPU");
            if (profile.StemsFixLowerPriority) fixParts.Add("Lower priority");
            if (profile.StemsFixReducedQuality) fixParts.Add("Prepare with reduced quality");
            string stemsFixValue = string.Join(", ", fixParts);

            SetVal(perf, "stemsRealtimeSeparation", profile.StemsRealtimeSeparation);
            SetVal(perf, "stemsGPU", profile.StemsGPU);
            SetVal(perf, "stemsSavedStems", profile.StemsSavedStems);
            SetVal(perf, "stemsFix", stemsFixValue);
            SetVal(perf, "pitchQuality", profile.PitchQuality);
            SetVal(perf, "scratchFilterQuality", profile.ScratchFilterQuality);
            SetVal(perf, "ultraLatency", profile.UltraLatency ? "yes" : "no");
            SetVal(perf, "songLoadPriority", profile.SongLoadPriority);
            SetVal(perf, "maxPreloadLength", profile.MaxPreloadLength.ToString());
            SetVal(perf, "maxStemLength", profile.MaxStemLength.ToString());
            SetVal(perf, "skinUseLowPowerGPU", profile.SkinUseLowPowerGPU);
            SetVal(perf, "skinFPS", profile.SkinFPS);
            SetVal(perf, "analyzeSongsOnView", profile.AnalyzeSongsOnView ? "yes" : "no");
            SetVal(perf, "experimentalFasterStartup", profile.ExperimentalFasterStartup ? "yes" : "no");

            SetVal(tags, "coverDownload", profile.CoverDownload);
            SetVal(tags, "getTagsAuto", profile.GetTagsAuto ? "yes" : "no");

            doc.Save(xmlPath);
            return backupName;
        }

        private static XElement GetOrCreateSection(XElement root, string name)
        {
            XElement? el = root.Element(name);
            if (el == null)
            {
                el = new XElement(name);
                root.Add(el);
            }
            return el;
        }

        private static string GetVal(XElement parent, string tagName, string defaultValue)
        {
            string? val = parent.Element(tagName)?.Value;
            return string.IsNullOrWhiteSpace(val) ? defaultValue : val.Trim();
        }

        private static void SetVal(XElement parent, string tagName, string value)
        {
            XElement? el = parent.Element(tagName);
            if (el == null)
            {
                parent.Add(new XElement(tagName, value));
            }
            else
            {
                el.Value = value;
            }
        }
    }
}
