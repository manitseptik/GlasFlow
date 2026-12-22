#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using TMPro;

public class BulkFontReplacer : EditorWindow
{
    private TMP_FontAsset targetFont;

    [MenuItem("GlasFlow/Tüm Yazıları Fredoka Yap")]
    public static void ShowWindow()
    {
        GetWindow<BulkFontReplacer>("Toplu Font Değiştirici");
    }

    private void OnGUI()
    {
        GUILayout.Label("Sahnedeki Tüm Yazıları Tek Tıkla Değiştir", EditorStyles.boldLabel);
        GUILayout.Space(10);

        targetFont = (TMP_FontAsset)EditorGUILayout.ObjectField("Yeni Font (SDF):", targetFont, typeof(TMP_FontAsset), false);

        GUILayout.Space(10);

        if (GUILayout.Button("Sahnedeki TÜM Yazılara Uygula", GUILayout.Height(35)))
        {
            if (targetFont == null)
            {
                EditorUtility.DisplayDialog("Hata", "Önce yukarıya Fredoka-Bold SDF fontunu sürükle kanka!", "Tamam");
                return;
            }

            // Kapalı (inactive) paneller dahil sahnedeki tüm TextMeshProUGUI objelerini bul
            TextMeshProUGUI[] allTexts = FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int count = 0;

            foreach (TextMeshProUGUI text in allTexts)
            {
                Undo.RecordObject(text, "Bulk Font Replace");
                text.font = targetFont;
                EditorUtility.SetDirty(text);
                count++;
            }

            // Eğer sahnede 3D TextMeshPro (UI dışı) varsa onları da değiştir
            TextMeshPro[] all3DTexts = FindObjectsByType<TextMeshPro>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (TextMeshPro text3D in all3DTexts)
            {
                Undo.RecordObject(text3D, "Bulk Font Replace");
                text3D.font = targetFont;
                EditorUtility.SetDirty(text3D);
                count++;
            }

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Bitti!", $"Toplam {count} yazının fontu başarıyla değiştirildi!", "Süper");
        }
    }
}
#endif
