using System;
using System.IO;
using System.Linq;
using UnityEngine;
using U = UnityEngine.UI;

namespace MikuAssistant.UI
{
    public partial class AvatarChatUI
    {
        private RectTransform choice;
        private string factsPath;
        private string FactsPath => factsPath ??= Path.Combine(Application.persistentDataPath,
            Environment.GetEnvironmentVariable("MIKU_TEST_MEMORY") == "1"
                ? "chatMemories.test.txt" : "chatMemories.txt");

        private static bool ValidFact(string s) => !string.IsNullOrWhiteSpace(s) &&
            s.Length <= 120 && !s.Any(char.IsControl);

        private string[] ReadFacts()
        {
            try
            {
                var facts = File.ReadAllLines(FactsPath);
                if (facts.Length <= 10 && facts.All(ValidFact)) return facts;
            }
            catch (FileNotFoundException) { return Array.Empty<string>(); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            Message("Não consegui ler as memórias. O arquivo foi preservado.", false);
            return Array.Empty<string>();
        }

        private void DismissChoice()
        {
            if (!choice) return;
            choice.gameObject.SetActive(false);
            Destroy(choice.gameObject);
            choice = null;
            Refresh();
        }

        private void ConfirmFact(string fact, bool remove)
        {
            if (!ValidFact(fact))
            {
                Message("Use uma linha com até 120 caracteres após /lembrar.", false);
                return;
            }
            var facts = ReadFacts();
            if (!remove && facts.Contains(fact, StringComparer.OrdinalIgnoreCase))
            {
                Message("Já guardei essa lembrança.", false);
                return;
            }
            if (!remove && facts.Length >= 10)
            {
                Message("As 10 vagas estão ocupadas. Veja Memórias para liberar espaço.", false);
                return;
            }
            Message((remove ? "Excluir esta lembrança?" : "Guardar neste computador?") + "\n" + fact, false);
            var row = choice = Box(content, "Confirmar", 0, 0, 336, 38);
            row.gameObject.AddComponent<U.LayoutElement>().preferredHeight = 38;
            Button(Card(row, "Recusar", 0, 0, 132, 36, Surface), "Cancelar", 15, Color.white,
                () => { DismissChoice(); Message("Nada foi alterado.", false); }, out _);
            Button(Card(row, "Aceitar", 144, 0, 132, 36, Mint), remove ? "Excluir" : "Salvar", 15, Ink,
                () =>
                {
                    if (!IsOpen || choice != row) return;
                    DismissChoice();
                    CommitFact(facts, fact, remove);
                }, out _);
        }

        private void CommitFact(string[] before, string fact, bool remove)
        {
            string temp = FactsPath + "." + Guid.NewGuid().ToString("N");
            try
            {
                bool exists = File.Exists(FactsPath);
                var current = exists ? File.ReadAllLines(FactsPath) : Array.Empty<string>();
                if (!current.SequenceEqual(before)) throw new IOException();
                File.WriteAllLines(temp, remove ? before.Where(x => x != fact) : before.Append(fact));
                if (exists) File.Replace(temp, FactsPath, null);
                else File.Move(temp, FactsPath);
                Message(remove ? "Lembrança excluída." : "Lembrança salva neste computador.", false);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Message("Não consegui atualizar as memórias. Confira o arquivo e tente de novo.", false);
            }
            finally
            {
                try { File.Delete(temp); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        private void ListFacts()
        {
            var facts = ReadFacts();
            Message($"Memórias locais ({facts.Length}/10)\nUse /lembrar seguido de um fato ou /esquecer seguido do número.", false);
            for (int i = 0; i < facts.Length; i++) Message($"{i + 1}. {facts[i]}", false);
        }

        private bool MemoryCommand(string message)
        {
            var parts = message.Split(new[] { ' ' }, 2);
            var value = parts.Length > 1 ? parts[1].Trim() : "";
            switch (parts[0].ToLowerInvariant())
            {
                case "/memorias": case "/memórias": ListFacts(); break;
                case "/lembrar": ConfirmFact(value, false); break;
                case "/esquecer":
                    var facts = ReadFacts();
                    if (int.TryParse(value, out int i) && i > 0 && i <= facts.Length)
                        ConfirmFact(facts[i - 1], true);
                    else Message("Confira o número em Memórias e use /esquecer 1, por exemplo.", false);
                    break;
                default: return false;
            }
            return true;
        }

        private void SuggestFact(string message)
        {
            if (!ValidFact(message) || message.Contains("?")) return;
            string[] prefixes = { "meu nome é ", "me chamo ", "gosto de ", "eu gosto de ",
                "eu adoro ", "adoro ", "minha cor favorita é ", "minha música favorita é " };
            if (prefixes.Any(p => message.StartsWith(p, StringComparison.OrdinalIgnoreCase)) &&
                !ReadFacts().Contains(message, StringComparer.OrdinalIgnoreCase))
                ConfirmFact(message, false);
        }
    }
}
