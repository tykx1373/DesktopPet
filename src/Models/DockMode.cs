using System.Text.Json.Serialization;

namespace DesktopPet.Models;

/// <summary>待机自动归位模式：贴屏幕边缘，或回到用户自选的停靠区。</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum DockMode
{
    Edge,
    Custom,
}
