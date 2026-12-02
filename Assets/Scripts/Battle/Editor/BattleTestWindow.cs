#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace CardGamePrototype.Battle.Editor
{
    /// <summary>Editor adapter only. The runner and test player contain no Editor/scene dependencies.</summary>
    public sealed class BattleTestWindow : EditorWindow
    {
        [SerializeField] private BattleTestScenario _scenario;
        [SerializeField] private string _reportText = string.Empty;
        [SerializeField] private string _status = string.Empty;
        [SerializeField] private bool _hasError;
        private Vector2 _scroll;

        [MenuItem("Card Game/Battle Test")]
        public static void Open()
        {
            BattleTestWindow window = GetWindow<BattleTestWindow>("Тестовий бій");
            if (window._scenario == null)
                window._scenario = AssetDatabase.LoadAssetAtPath<BattleTestScenario>("Assets/Data/Resources/Prototype/Configuration/BattleTest.asset");
            window.minSize = new Vector2(620f, 500f);
            window.Show();
        }

        private void OnGUI()
        {
            _scenario = (BattleTestScenario)EditorGUILayout.ObjectField("Сценарій", _scenario, typeof(BattleTestScenario), false);
            if (_scenario == null)
            {
                EditorGUILayout.HelpBox("Оберіть сценарій або створіть його через Assets > Create > Card Game > Battle Test Scenario.", MessageType.Info);
                return;
            }
            var serialized = new SerializedObject(_scenario);
            serialized.Update();
            Draw(serialized, "_startingDeck", "Стартова колода");
            Draw(serialized, "_encounter", "Зіткнення");
            Draw(serialized, "_enemyAI", "Налаштування ШІ ворогів");
            Draw(serialized, "_seed", "Seed");
            Draw(serialized, "_fullHealth", "Повне здоров’я");
            if (!serialized.FindProperty("_fullHealth").boolValue) Draw(serialized, "_initialHealth", "Початкове здоров’я");
            Draw(serialized, "_turnLimit", "Ліміт ходів гравця");
            Draw(serialized, "_actionLimit", "Ліміт команд");
            serialized.ApplyModifiedProperties();
            EditorGUILayout.LabelField("Гравець: RuleBasedTestPlayer v1; вороги: "
                + (_scenario.EnemyAI != null ? _scenario.EnemyAI.ToString() : "Random (без конфігурації)"), EditorStyles.wordWrappedLabel);
            using (new EditorGUI.DisabledScope(EditorApplication.isCompiling))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Запустити бій")) Run(false);
                if (GUILayout.Button("Перевірити повторюваність")) Run(true);
            }
            if (!string.IsNullOrEmpty(_status)) EditorGUILayout.HelpBox(_status, _hasError ? MessageType.Error : MessageType.Info);
            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(_reportText)))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Копіювати звіт")) EditorGUIUtility.systemCopyBuffer = _reportText;
                if (GUILayout.Button("Зберегти звіт…"))
                {
                    string path = EditorUtility.SaveFilePanel("Зберегти журнал бою", "", "battle-test.txt", "txt");
                    if (!string.IsNullOrEmpty(path)) File.WriteAllText(path, _reportText, new UTF8Encoding(false));
                }
            }
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.TextArea(_reportText, GUILayout.ExpandHeight(true), GUILayout.MinHeight(220f));
            EditorGUILayout.EndScrollView();
        }

        private static void Draw(SerializedObject serialized, string name, string label)
            => EditorGUILayout.PropertyField(serialized.FindProperty(name), new GUIContent(label));

        private void Run(bool verify)
        {
            _scroll = Vector2.zero;
            _reportText = string.Empty;
            _status = string.Empty;
            _hasError = false;
            try
            {
                AssetDatabase.SaveAssetIfDirty(_scenario);
                BattleTestReport report = BattleTestRunner.Run(_scenario);
                _reportText = report.ToText();
                _status = report.StopReason + "; ходів: " + report.TurnsPlayed + "; команд: " + report.Steps.Count
                    + "; здоров’я: " + report.PlayerHealth + "/" + report.PlayerMaxHealth;
                if (verify)
                {
                    string repeated = BattleTestRunner.Run(_scenario).ToText();
                    if (!string.Equals(_reportText, repeated, StringComparison.Ordinal))
                        throw new InvalidOperationException("Повторні запуски дали різні журнали.");
                    _status += ". Два журнали повністю збігаються.";
                }
                _hasError = !string.IsNullOrEmpty(report.Error);
                if (_hasError) Debug.LogError(report.Error);
                Debug.Log("[Battle Test] " + _status);
            }
            catch (Exception exception)
            {
                _reportText += "\nПОМИЛКА ЗАПУСКУ:\n" + exception;
                _status = "Помилка запуску. Дивіться журнал і Console.";
                _hasError = true;
                Debug.LogException(exception);
            }
        }
    }
}
#endif
