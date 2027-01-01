using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace Changbyeon.EditorTools
{
    public static class BuildTool
    {
        [MenuItem("창변/Windows 빌드")]
        public static void Windows() => Build("build/windows/Changbyeon.exe", "창변");

        [MenuItem("창변/개발자용 테스트 빌드")]
        public static void WindowsDevelopment() => Build("build/dev/Changbyeon.exe", "창변 - 개발자 버전", "CHANGBYEON_DEV");

        static void Build(string path, string title, params string[] defines)
        {
            // 제품 이름이 창 제목줄에 나옵니다.
            string name = PlayerSettings.productName;
            BuildReport report;
            try
            {
                PlayerSettings.productName = title;
                // 유니티의 개발 빌드는 네트워크를 열어 방화벽 창이 뜨므로, 테스트 기능만 넣은 일반 빌드를 만듭니다.
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Select(s => s.path).ToArray(),
                    locationPathName = path,
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    extraScriptingDefines = defines
                });
            }
            finally
            {
                PlayerSettings.productName = name;
                AssetDatabase.SaveAssets();
            }
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("빌드에 실패했습니다.");
            // 게임과 글꼴의 라이선스 전문을 함께 넣습니다.
            string licenses = Path.Combine(Path.GetDirectoryName(path), "licenses");
            Directory.CreateDirectory(licenses);
            File.Copy("LICENSE", Path.Combine(licenses, "LICENSE-Changbyeon.txt"), true);
            foreach (string file in Directory.GetFiles("Assets/Fonts", "OFL-*.txt"))
                File.Copy(file, Path.Combine(licenses, Path.GetFileName(file)), true);
            CleanForSharing(Path.GetDirectoryName(path));
        }

        /// <summary>디버그 파일과 만든 컴퓨터의 폴더 이름을 뺍니다.</summary>
        static void CleanForSharing(string folder)
        {
            foreach (string d in Directory.GetDirectories(folder, "*DoNotShip")) Directory.Delete(d, true);
            foreach (string f in Directory.GetFiles(folder, "*.pdb", SearchOption.AllDirectories)) File.Delete(f);
            string dll = Directory.GetFiles(folder, "Changbyeon.dll", SearchOption.AllDirectories).Single();
            var latin = Encoding.GetEncoding(28591);
            string here = latin.GetString(Encoding.UTF8.GetBytes(Path.GetFullPath(".")));
            string text = latin.GetString(File.ReadAllBytes(dll));
            File.WriteAllBytes(dll, latin.GetBytes(text.Replace(here, new string('_', here.Length))));
        }
    }
}
