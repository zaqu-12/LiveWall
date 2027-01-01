using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace LiveWall.Core.Gallery
{
    [DataContract]
    public sealed class OnlineGalleryCatalog
    {
        public OnlineGalleryCatalog()
        {
            Items = new List<OnlineGalleryItem>();
        }

        [DataMember(Name = "schemaVersion")]
        public int SchemaVersion { get; set; }

        [DataMember(Name = "generatedAt")]
        public string GeneratedAt { get; set; }

        [DataMember(Name = "items")]
        public List<OnlineGalleryItem> Items { get; set; }
    }

    [DataContract]
    public sealed class OnlineGalleryItem
    {
        [DataMember(Name = "id")]
        public string Id { get; set; }

        [DataMember(Name = "title")]
        public string Title { get; set; }

        [DataMember(Name = "description")]
        public string Description { get; set; }

        [DataMember(Name = "imageUrl")]
        public string ImageUrl { get; set; }

        [DataMember(Name = "imageSize")]
        public long ImageSize { get; set; }

        [DataMember(Name = "imageSha256")]
        public string ImageSha256 { get; set; }

        [DataMember(Name = "thumbUrl")]
        public string ThumbUrl { get; set; }

        [DataMember(Name = "width")]
        public int Width { get; set; }

        [DataMember(Name = "height")]
        public int Height { get; set; }

        [DataMember(Name = "license")]
        public string License { get; set; }

        [DataMember(Name = "source")]
        public string Source { get; set; }

        [DataMember(Name = "author")]
        public string Author { get; set; }

        [IgnoreDataMember]
        public Uri ImageUri { get; set; }

        [IgnoreDataMember]
        public Uri ThumbUri { get; set; }
    }
}
