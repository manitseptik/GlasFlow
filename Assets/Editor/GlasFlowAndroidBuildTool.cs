using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;
using Process = System.Diagnostics.Process;

namespace GlasFlow.Editor
{
    public class GlasFlowAndroidBuildTool : EditorWindow
    {
        private const string ScenePath = "Assets/Scenes/GlasFlowScene.unity";
        private const string KeystorePath = "Keystore/glasflow.keystore";
        private const string Alias = "glasflow";
        private const string Version = "1.0.0";
        private const string OutputFolder = "Builds/Android";
        private static string _keystorePassword = "";
        private static string _aliasPassword = "";
        private string _storeInput = "";
        private string _keyInput = "";

        [MenuItem("GlasFlow/Prepare Android Release Settings")]
        public static void Prepare()
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException("GlasFlow sahnesi bulunamadı.", ScenePath);

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                throw new InvalidOperationException("Android platformuna geçilemedi. Android Build Support kurulumunu kontrol edin.");

            PlayerSettings.companyName = "MuMa Studio";
            PlayerSettings.productName = "GlasFlow";
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.mumastudio.glasflow");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            ConfigurePackaging();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("GlasFlow Android release ayarları hazır. Sahne index 0.");
        }

        [MenuItem("GlasFlow/Setup Keystore Path")]
        public static void SetupKeystore()
        {
            if (!File.Exists(KeystorePath))
            {
                Debug.LogWarning("Keystore/glasflow.keystore bulunamadı. Dosyayı proje köküne yerleştirin ve Android Publishing Settings bölümünü kontrol edin.");
                EditorApplication.ExecuteMenuItem("Edit/Project Settings...");
                SettingsService.OpenProjectSettings("Project/Player");
                return;
            }

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = KeystorePath;
            PlayerSettings.Android.keyaliasName = Alias;
            AssetDatabase.SaveAssets();
            GetWindow<GlasFlowAndroidBuildTool>("Android Signing");
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Android imzalama", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Parolalar yalnızca bu Editor oturumu için bellekte tutulur.", MessageType.Info);
            _storeInput = EditorGUILayout.PasswordField("Keystore parolası", _storeInput);
            _keyInput = EditorGUILayout.PasswordField("Alias parolası", _keyInput);
            if (GUILayout.Button("Oturum için kaydet"))
            {
                if (!File.Exists(KeystorePath) || string.IsNullOrEmpty(_storeInput) || string.IsNullOrEmpty(_keyInput))
                {
                    EditorGUILayout.HelpBox("Keystore dosyası ve iki parola gereklidir.", MessageType.Warning);
                    return;
                }
                if (!ValidateSigning(_storeInput, _keyInput, out string error))
                {
                    _validationError = error;
                    return;
                }
                _validationError = null;
                _keystorePassword = _storeInput;
                _aliasPassword = _keyInput;
                ApplySigning();
                _storeInput = _keyInput = "";
                Close();
            }
            if (!string.IsNullOrEmpty(_validationError))
                EditorGUILayout.HelpBox(_validationError, MessageType.Error);
        }

        private string _validationError;

        private static void ConfigurePackaging()
        {
            PlayerSettings.Android.splitApplicationBinary = false;
            PlayerSettings.Android.buildApkPerCpuArchitecture = false;
            EditorUserBuildSettings.buildAppBundle = false;
        }

        private static bool ValidateSigning(string storePassword, string keyPassword, out string error)
        {
            error = null;
            if (!File.Exists(KeystorePath) || string.IsNullOrEmpty(storePassword) || string.IsNullOrEmpty(keyPassword))
            {
                error = "Keystore dosyası ve iki parola gereklidir.";
                return false;
            }

            string javaHome = Path.Combine(EditorApplication.applicationContentsPath,
                "PlaybackEngines", "AndroidPlayer", "OpenJDK");
            string keytool = Path.Combine(javaHome, "bin",
                Application.platform == RuntimePlatform.WindowsEditor ? "keytool.exe" : "keytool");
            if (!File.Exists(keytool))
            {
                error = "Unity Android OpenJDK keytool bulunamadı. Android Build Support ve OpenJDK modüllerini kurun.";
                return false;
            }

            // CSR imzalama hem store parolasını hem alias'ın özel anahtar parolasını doğrular.
            var start = new ProcessStartInfo
            {
                FileName = keytool,
                Arguments = "-certreq -keystore \"" + Path.GetFullPath(KeystorePath) +
                    "\" -alias " + Alias + " -storepass:env GLASFLOW_STORE_PASS -keypass:env GLASFLOW_KEY_PASS",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            start.EnvironmentVariables["GLASFLOW_STORE_PASS"] = storePassword;
            start.EnvironmentVariables["GLASFLOW_KEY_PASS"] = keyPassword;
            try
            {
                using (Process process = Process.Start(start))
                {
                    if (process == null) throw new IOException("keytool başlatılamadı.");
                    var stdout = process.StandardOutput.ReadToEndAsync();
                    var stderr = process.StandardError.ReadToEndAsync();
                    if (!process.WaitForExit(15000))
                    {
                        process.Kill();
                        error = "Keystore doğrulaması zaman aşımına uğradı.";
                        return false;
                    }
                    string diagnostics = stderr.GetAwaiter().GetResult();
                    stdout.GetAwaiter().GetResult();
                    if (process.ExitCode == 0) return true;
                    error = "Keystore doğrulanamadı. Dosya, glasflow alias'ı ve iki parolayı kontrol edin.";
                    if (diagnostics.Contains("does not exist"))
                        error = "Keystore içinde glasflow alias'ı bulunamadı.";
                    return false;
                }
            }
            catch (Exception exception)
            {
                error = "keytool doğrulaması çalıştırılamadı: " + exception.GetType().Name;
                return false;
            }
        }

        [MenuItem("GlasFlow/Clean Android Build Cache")]
        public static void CleanAndroidCache()
        {
            if (BuildPipeline.isBuildingPlayer || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Cache temizliği için build ve Play Mode durdurulmalı.");

            string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string cache = Path.GetFullPath(Path.Combine(project, "Library", "Bee", "Android"));
            if (!Directory.Exists(cache))
            {
                Debug.Log("Android Bee cache klasörü bulunamadı.");
                return;
            }
            if (!EditorUtility.DisplayDialog("Android build cache",
                "Library/Bee/Android silinecek. Sonraki build bu önbelleği yeniden oluşturur.", "Temizle", "İptal"))
                return;

            try
            {
                Directory.Delete(cache, true);
                Debug.Log("Android Bee build cache temizlendi.");
            }
            catch (Exception error)
            {
                Debug.LogError("Android cache temizlenemedi: " + error.Message);
            }
        }

        private static void ApplySigning()
        {
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = KeystorePath;
            PlayerSettings.Android.keyaliasName = Alias;
            PlayerSettings.Android.keystorePass = _keystorePassword;
            PlayerSettings.Android.keyaliasPass = _aliasPassword;
        }

        [MenuItem("GlasFlow/Build Android APK (Release Ready)")]
        public static void BuildApk() => Build(false);

        [MenuItem("GlasFlow/Build Android AAB (Play Store)")]
        public static void BuildAab() => Build(true);

        private static void Build(bool bundle)
        {
            if (BuildPipeline.isBuildingPlayer || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Build için Play Mode'dan çıkın ve mevcut build'in bitmesini bekleyin.");

            if (!File.Exists(KeystorePath) || string.IsNullOrEmpty(_keystorePassword) || string.IsNullOrEmpty(_aliasPassword))
            {
                Debug.LogWarning("Release build için keystore ve oturum parolalarını hazırlayın.");
                SetupKeystore();
                return;
            }

            if (!ValidateSigning(_keystorePassword, _aliasPassword, out string signingError))
            {
                Debug.LogError(signingError);
                ClearPasswords();
                GetWindow<GlasFlowAndroidBuildTool>("Android Signing");
                return;
            }

            if (!EditorSceneManagerSavePrompt()) return;
            bool previousBundle = EditorUserBuildSettings.buildAppBundle;
            try
            {
                Prepare();
                ApplySigning();
                Directory.CreateDirectory(OutputFolder);
                string path = OutputFolder + "/GlasFlow_v" + Version + (bundle ? ".aab" : ".apk");
                EditorUserBuildSettings.buildAppBundle = bundle;
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = path,
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                });
                BuildSummary summary = report.summary;
                Debug.Log($"Android {summary.result} | Boyut {summary.totalSize / (1024.0 * 1024.0):F2} MiB | Hata {summary.totalErrors} | Uyarı {summary.totalWarnings}");
                if (summary.result == BuildResult.Succeeded)
                    EditorUtility.RevealInFinder(Path.GetFullPath(OutputFolder));
                else
                    foreach (var step in report.steps)
                        foreach (var message in step.messages)
                            if (message.type == LogType.Error || message.type == LogType.Exception)
                                Debug.LogError(message.content);
            }
            catch (Exception error)
            {
                Debug.LogError("Android Failed | " + error.Message);
                throw;
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = previousBundle;
                PlayerSettings.Android.keystorePass = "";
                PlayerSettings.Android.keyaliasPass = "";
                _keystorePassword = _aliasPassword = "";
            }
        }

        private static bool EditorSceneManagerSavePrompt() =>
            UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        [InitializeOnLoadMethod]
        private static void ClearPasswordsOnReload()
        {
            AssemblyReloadEvents.beforeAssemblyReload += ClearPasswords;
            EditorApplication.quitting += ClearPasswords;
        }

        private static void ClearPasswords()
        {
            _keystorePassword = _aliasPassword = "";
            PlayerSettings.Android.keystorePass = "";
            PlayerSettings.Android.keyaliasPass = "";
        }
    }
}
