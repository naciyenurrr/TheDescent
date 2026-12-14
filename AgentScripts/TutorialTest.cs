using System.Reflection;
using System.Text;
using TheDescent.Core;
using TheDescent.UI;
using UnityEngine;

public static class TutorialTest
{
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;

    public static string Main(string stage)
    {
        var g = Object.FindFirstObjectByType<TutorialGuide>();
        var sb = new StringBuilder();
        CanvasGroup Get(string n) => (CanvasGroup)typeof(TutorialGuide).GetField(n, F).GetValue(g);
        string Tip() => ((TMPro.TMP_Text)typeof(TutorialGuide).GetField("tipLabel", F).GetValue(g)).text;
        string Hint() => ((TMPro.TMP_Text)typeof(TutorialGuide).GetField("hintLabel", F).GetValue(g)).text;
        switch (stage)
        {
            case "continue": typeof(TutorialGuide).GetMethod("OnContinue", F).Invoke(g, null); break;
            case "look": typeof(TutorialGuide).GetField("lookAmount", F).SetValue(g, 500f); break;
            case "walk": typeof(TutorialGuide).GetField("walked", F).SetValue(g, 10f); break;
            case "hint": typeof(TutorialGuide).GetMethod("OnHint", F).Invoke(g, null); break;
        }
        sb.AppendLine($"state={GameStateManager.Instance.State} intro={Get("introGroup").alpha} tip={Get("tipGroup").alpha} hint={Get("hintGroup").alpha}");
        sb.AppendLine("tip: " + Tip().Replace("\n", " | "));
        if (Get("hintGroup").alpha > 0) sb.AppendLine("hint: " + Hint().Replace("\n", " | "));
        return sb.ToString();
    }
}
