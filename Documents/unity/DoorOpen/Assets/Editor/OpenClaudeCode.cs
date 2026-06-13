using UnityEditor;
using System.Diagnostics;

public class OpenClaudeCode : Editor
{
    [MenuItem("Tools/Open Claude Code")]
    static void OpenClaude()
    {
        string projectPath = UnityEngine.Application.dataPath.Replace("/Assets", "").Replace("/", "\\");
        
        Process.Start(new ProcessStartInfo
        {
            FileName = "C:\\Program Files\\Git\\bin\\bash.exe",
            Arguments = $"--login -i -c \"cd '{projectPath}' && claude\"",
            UseShellExecute = true
        });
    }
}