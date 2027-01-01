using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace LiveWall.Core.Official
{
    [DataContract]
    public sealed class OfficialFeed
    {
        public OfficialFeed()
        {
            Packs = new List<OfficialPack>();
        }

        [DataMember(Name = "schemaVersion")]
        public int SchemaVersion { get; set; }

        [DataMember(Name = "generatedAt")]
        public string GeneratedAt { get; set; }

        [DataMember(Name = "packs")]
        public List<OfficialPack> Packs { get; set; }

        [DataMember(Name = "app")]
        public OfficialAppUpdate App { get; set; }
    }

    [DataContract]
    public sealed class OfficialPack
    {
        public OfficialPack()
        {
            Items = new List<OfficialPackItem>();
        }

        [DataMember(Name = "id")]
        public string Id { get; set; }

        [DataMember(Name = "name")]
        public string Name { get; set; }

        [DataMember(Name = "version")]
        public string Version { get; set; }

        [DataMember(Name = "description")]
        public string Description { get; set; }

        [DataMember(Name = "license")]
        public string License { get; set; }

        [DataMember(Name = "source")]
        public string Source { get; set; }

        [DataMember(Name = "items")]
        public List<OfficialPackItem> Items { get; set; }

        [DataMember(Name = "packageUrl")]
        public string PackageUrl { get; set; }

        [DataMember(Name = "packageSize")]
        public long PackageSize { get; set; }

        [DataMember(Name = "packageSha256")]
        public string PackageSha256 { get; set; }

        [DataMember(Name = "coverUrl")]
        public string CoverUrl { get; set; }

        [DataMember(Name = "coverSha256")]
        public string CoverSha256 { get; set; }
    }

    [DataContract]
    public sealed class OfficialPackManifest
    {
        public OfficialPackManifest()
        {
            Items = new List<OfficialPackItem>();
        }

        [DataMember(Name = "schemaVersion")]
        public int SchemaVersion { get; set; }

        [DataMember(Name = "id")]
        public string Id { get; set; }

        [DataMember(Name = "name")]
        public string Name { get; set; }

        [DataMember(Name = "version")]
        public string Version { get; set; }

        [DataMember(Name = "description")]
        public string Description { get; set; }

        [DataMember(Name = "license")]
        public string License { get; set; }

        [DataMember(Name = "source")]
        public string Source { get; set; }

        [DataMember(Name = "items")]
        public List<OfficialPackItem> Items { get; set; }
    }

    [DataContract]
    public sealed class OfficialPackItem
    {
        [DataMember(Name = "title")]
        public string Title { get; set; }

        [DataMember(Name = "file")]
        public string File { get; set; }

        [DataMember(Name = "size")]
        public long Size { get; set; }

        [DataMember(Name = "sha256")]
        public string Sha256 { get; set; }

        [DataMember(Name = "license")]
        public string License { get; set; }

        [DataMember(Name = "source")]
        public string Source { get; set; }
    }

    [DataContract]
    public sealed class OfficialAppUpdate
    {
        [DataMember(Name = "latestVersion")]
        public string LatestVersion { get; set; }

        [DataMember(Name = "downloadPageUrl")]
        public string DownloadPageUrl { get; set; }

        [DataMember(Name = "publishedAt")]
        public string PublishedAt { get; set; }

        [DataMember(Name = "releaseNotes")]
        public string ReleaseNotes { get; set; }
    }

    [DataContract]
    public sealed class InstalledPackState
    {
        public InstalledPackState()
        {
            Packs = new List<InstalledPackRecord>();
        }

        [DataMember(Name = "schemaVersion")]
        public int SchemaVersion { get; set; }

        [DataMember(Name = "packs")]
        public List<InstalledPackRecord> Packs { get; set; }
    }

    [DataContract]
    public sealed class InstalledPackRecord
    {
        public InstalledPackRecord()
        {
            Assets = new List<InstalledPackAsset>();
        }

        [DataMember(Name = "packId")]
        public string PackId { get; set; }

        [DataMember(Name = "name")]
        public string Name { get; set; }

        [DataMember(Name = "version")]
        public string Version { get; set; }

        [DataMember(Name = "installedAtUtc")]
        public string InstalledAtUtc { get; set; }

        [DataMember(Name = "packageSha256")]
        public string PackageSha256 { get; set; }

        [DataMember(Name = "assets")]
        public List<InstalledPackAsset> Assets { get; set; }
    }

    [DataContract]
    public sealed class InstalledPackAsset
    {
        [DataMember(Name = "wallpaperId")]
        public string WallpaperId { get; set; }

        [DataMember(Name = "title")]
        public string Title { get; set; }

        [DataMember(Name = "file")]
        public string File { get; set; }

        [DataMember(Name = "sha256")]
        public string Sha256 { get; set; }
    }

    [DataContract]
    public sealed class OfficialFeedCacheEnvelope
    {
        [DataMember(Name = "feedUri")]
        public string FeedUri { get; set; }

        [DataMember(Name = "fetchedAtUtc")]
        public string FetchedAtUtc { get; set; }

        [DataMember(Name = "feedJson")]
        public string FeedJson { get; set; }
    }

    public sealed class OfficialCheckResult
    {
        public OfficialFeed Feed { get; set; }
        public string FeedUri { get; set; }
        public DateTime CheckedAtLocal { get; set; }
        public bool UsedCache { get; set; }
        public string Warning { get; set; }
    }

    public sealed class OfficialInstallResult
    {
        public OfficialPack Pack { get; set; }
        public InstalledPackRecord Record { get; set; }
        public int ImportedCount { get; set; }
        public int DuplicateCount { get; set; }
        public bool Updated { get; set; }
        public bool UsedCachedPackage { get; set; }
    }

    public sealed class OfficialProgress
    {
        public OfficialProgress(double percent, string message)
        {
            Percent = Math.Max(0, Math.Min(100, percent));
            Message = message ?? string.Empty;
        }

        public double Percent { get; private set; }
        public string Message { get; private set; }
    }

    public sealed class OfficialPackImportFile
    {
        public string FilePath { get; set; }
        public string Title { get; set; }
    }
}
