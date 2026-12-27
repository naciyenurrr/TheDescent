"""Joins the staged play tests into one script (StoryChain.cs) that runs a list of stages in one go. Usage: python make_story.py <output.cs>"""
import re, sys, os
here = os.path.dirname(os.path.abspath(__file__)); usings, bodies = set(), []
for f in ['F7', 'F6', 'F5', 'F4', 'F3', 'F21']:
    s = open(os.path.join(here, f'Playtest{f}.cs'), encoding='utf-8').read()
    usings |= set(re.findall(r'^using [^;=(]+;', s, re.M)); bodies.append(re.sub(r'^using [^;(]+;\s*?\n', '', s, flags=re.M).replace('static string Main(', 'static string Run('))
driver = '''
/// <summary>Arg: "output file|F7:loop F7:ride:4 ..." (stage, then seconds of game time to wait).</summary>
public static class StoryChain
{
    static System.Collections.Generic.Queue<string> todo; static float until; static string Out;
    public static string Main(string arg)
    {
        var a = arg.Split('|'); Out = a[0]; System.IO.File.WriteAllText(Out, ""); todo = new System.Collections.Generic.Queue<string>(a[1].Split(' ')); until = 0f; Time.timeScale = 3f; Application.runInBackground = true; SaveManager.Instance.AutosaveEnabled = false;
        UnityEditor.EditorApplication.update += Tick; return "started";
    }
    static void Tick()
    {
        if (!Application.isPlaying) { UnityEditor.EditorApplication.update -= Tick; return; }
        if (Time.time < until) return;
        if (todo.Count == 0) { UnityEditor.EditorApplication.update -= Tick; Time.timeScale = 1f; System.IO.File.AppendAllText(Out, "DONE\\n"); return; }
        var p = todo.Dequeue().Split(':'); string r;
        try { r = p[0] switch { "F7" => PlaytestF7.Run(p[1]), "F6" => PlaytestF6.Run(p[1]), "F5" => PlaytestF5.Run(p[1]), "F4" => PlaytestF4.Run(p[1]), "F3" => PlaytestF3.Run(p[1]), _ => PlaytestF21.Run(p[1]) }; }
        catch (System.Exception e) { r = "EXC " + e; }
        System.IO.File.AppendAllText(Out, $"== {p[0]} {p[1]}\\n{r}\\n"); until = Time.time + (p.Length > 2 ? float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture) : 0.6f);
    }
}
'''
open(sys.argv[1], 'w', encoding='utf-8', newline='\n').write('\n'.join(sorted(usings)) + '\n' + '\n'.join(bodies) + driver)
