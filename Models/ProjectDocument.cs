using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace tdg_dash_studio.Models
{
    public class ProjectDocument
    {
        public ProjectMetadata? Metadata { get; set; }
        public CanvasSettings? Canvas { get; set; }
        public List<int>? Pages { get; set; }
        public ProjectAssets? Assets { get; set; }
        public List<Element>? Elements { get; set; }
    }
    
    public class ProjectMetadata
    {
        public string? Format { get; set; }
        public string? Version { get; set; }
        public string? App { get; set; }
        public string? CreatedAt { get; set; }
        public string? ModifiedAt { get; set; }
        public int TotalPages { get; set; }
    }
    
    public class CanvasSettings
    {
        public int Width { get; set; }
        public int Height { get; set; }
    }
}