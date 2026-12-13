using UnityEditor;
using UnityEngine;

namespace Touchline.Editor
{
    // Workflow compile.yml : si cette méthode s'exécute, tous les scripts ont compilé (sinon Unity quitte avant avec les erreurs).
    public static class CiCompileCheck
    {
        public static void Run()
        {
            Debug.Log("TOUCHLINE_COMPILE_OK");
            EditorApplication.Exit(0);
        }
    }
}
