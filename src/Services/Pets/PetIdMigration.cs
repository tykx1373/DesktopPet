namespace DesktopPet.Services;

/// <summary>旧版内置形象 ID 的兼容映射（合并进新的奶蛙形象）。</summary>
public static class PetIdMigration
{
    public static string Normalize(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return "";
        }

        return id switch
        {
            "naiwa-orange" or "naiwa-arms" or "naiwa-hi" => "naiwa",
            _ => id,
        };
    }
}
