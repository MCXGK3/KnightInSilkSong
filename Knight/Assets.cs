using System.IO;

namespace Knight;

public static class Assets
{
    public static Stream OpenKnightBundle() => Open("knight");
    public static Stream OpenShaderBundle() => Open("shader");
    public static Stream OpenMaterialShaderMap() => Open("MaterialShaderMap.json");
    public static Stream OpenSprite(string name) => Open($"Sprites.{name}.png");

    private static Stream Open(string name)
    {
        var path = $"Knight.Resources.{name}";
        return typeof(Assets).Assembly.GetManifestResourceStream(path)
            ?? throw new FileNotFoundException($"Missing embedded Knight resource '{path}'.", path);
    }
}
