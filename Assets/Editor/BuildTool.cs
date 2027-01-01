using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace Changbyeon.EditorTools
{
    public static class BuildTool
    {
        [MenuItem("창변/Windows 빌드")]
        public static void Windows() => Build("build/windows/Changbyeon.exe", BuildOptions.None);

        [MenuItem("창변/개발자용 테스트 빌드")]
        public static void WindowsDevelopment() => Build("build/dev/Changbyeon.exe", BuildOptions.Development);

        static void Build(string path, BuildOptions options)
        {
            var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, path, BuildTarget.StandaloneWindows64, options);
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("빌드에 실패했습니다.");
            // 게임과 글꼴의 라이선스 전문을 함께 넣습니다.
            string licenses = Path.Combine(Path.GetDirectoryName(path), "licenses");
            Directory.CreateDirectory(licenses);
            File.Copy("LICENSE", Path.Combine(licenses, "LICENSE-Changbyeon.txt"), true);
            foreach (string file in Directory.GetFiles("Assets/Fonts", "OFL-*.txt"))
                File.Copy(file, Path.Combine(licenses, Path.GetFileName(file)), true);
        }
    }
}
