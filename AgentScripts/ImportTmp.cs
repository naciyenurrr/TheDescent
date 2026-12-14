public static class ImportTmp
{
    public static string Main()
    {
        UnityEditor.AssetDatabase.ImportPackage("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage", false);
        return "queued";
    }
}
