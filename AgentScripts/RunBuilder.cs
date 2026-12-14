public static class RunBuilder
{
    public static string Main()
    {
        TheDescent.EditorTools.GameSceneBuilder.Build();
        return "built " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
    }
}
