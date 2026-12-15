using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace Spawacz_DevTools
{
	/// <summary>English text is the key; Polish is looked up when the language is "pl".</summary>
	internal static class Localizer
	{
		private static readonly Dictionary<string, string> Pl = new Dictionary<string, string>
		{
			// main window / tray
			["Everyday developer toolbox"] = "Codzienne narzędzia programisty",
			["Tools"] = "Narzędzia",
			["Quick actions"] = "Szybkie akcje",
			["Settings"] = "Ustawienia",
			["Open Spawacz DevTools"] = "Otwórz Spawacz DevTools",
			["PowerShell history cleaner"] = "Czyszczenie historii PowerShell",
			["Downloader"] = "Pobieranie plików",
			["Base64 converter"] = "Konwerter Base64",
			["AI assistant"] = "Asystent AI",
			["Could not start AI assistant"] = "Nie można uruchomić asystenta AI",
			["Could not open AI assistant"] = "Nie można otworzyć asystenta AI",
			["Assistant server stopped unexpectedly"] = "Serwer asystenta nieoczekiwanie zakończył pracę",
			["Frontend: stopped"] = "Interfejs: zatrzymany",
			["Frontend: starting..."] = "Interfejs: uruchamianie...",
			["Frontend: ready"] = "Interfejs: gotowy",
			["Frontend: unresponsive"] = "Interfejs: nie odpowiada",
			["Frontend: stopping..."] = "Interfejs: zatrzymywanie...",
			["Frontend: failed"] = "Interfejs: błąd",
			["Frontend: stopped unexpectedly"] = "Interfejs: nieoczekiwane zatrzymanie",
			["Backend: checking..."] = "Backend: sprawdzanie...",
			["Backend: online"] = "Backend: dostępny",
			["Backend: offline"] = "Backend: niedostępny",
			["Ollama: checking..."] = "Ollama: sprawdzanie...",
			["Ollama: online"] = "Ollama: dostępna",
			["Ollama: offline"] = "Ollama: niedostępna",
			["Sync time"] = "Synchronizuj czas",
			["Proxy script: ON"] = "Skrypt proxy: WŁ.",
			["Proxy script: OFF"] = "Skrypt proxy: WYŁ.",
			["Proxy script: ON (click to turn off)"] = "Skrypt proxy: WŁ. (kliknij, aby wyłączyć)",
			["Proxy script: OFF (click to turn on)"] = "Skrypt proxy: WYŁ. (kliknij, aby włączyć)",
			["Proxy script"] = "Skrypt proxy",
			["VPN: ON"] = "VPN: WŁ.",
			["VPN: OFF"] = "VPN: WYŁ.",
			["VPN: ON (click to turn off)"] = "VPN: WŁ. (kliknij, aby wyłączyć)",
			["VPN: OFF (click to turn on)"] = "VPN: WYŁ. (kliknij, aby włączyć)",
			["VPN"] = "VPN",
			["VPN failed or cancelled"] = "VPN nieudany lub anulowany",
			["Enabled"] = "Włączono",
			["Disabled"] = "Wyłączono",
			["Time sync"] = "Synchronizacja czasu",
			["Syncing..."] = "Synchronizacja...",
			["Clock synchronized"] = "Zegar zsynchronizowany",
			["Sync failed or cancelled"] = "Synchronizacja nieudana lub anulowana",
			["Exit"] = "Zamknij",
			["Language"] = "Język",
			["Dark mode"] = "Tryb ciemny",
			["Close to tray"] = "Zamykaj do zasobnika",
			["Start minimized to tray"] = "Uruchamiaj zminimalizowany w zasobniku",

			// PowerShell cleaner
			["Console Cleaner"] = "Czyszczenie konsoli",
			["Save"] = "Zapisz",
			["Remove Duplicates"] = "Usuń duplikaty",
			["Reload file"] = "Wczytaj ponownie",
			["Command"] = "Polecenie",
			["Delete"] = "Usuń",

			// Downloader
			["Downloader Start"] = "Start pobierania",
			["Download Settings"] = "Ustawienia pobierania",
			["Url"] = "Adres URL",
			["Pause"] = "Pauza",
			["Paste"] = "Wklej",
			["Skip on Existed"] = "Pomiń istniejące",
			["Pararell Chunks"] = "Równoległe części",
			["Filename"] = "Nazwa pliku",
			["Logs"] = "Logi",
			["List"] = "Lista",
			["Single file"] = "Pojedynczy plik",
			["Destination open"] = "Otwórz folder docelowy",
			["Try Until Done"] = "Ponawiaj do skutku",
			["Download Progress"] = "Postęp pobierania",

			// Base64
			["Base64Form"] = "Konwerter Base64",
			["Convert to string"] = "Konwertuj na tekst",
			["Convert to Base64"] = "Konwertuj na Base64",
			["Output"] = "Wynik",
			["Input"] = "Dane wejściowe",
			["Switch Text"] = "Zamień teksty",
			["Copy Input"] = "Kopiuj wejście",
			["Copy Output"] = "Kopiuj wynik",
		};

		private sealed class State { public string Original; public string Applied; }
		private static readonly ConditionalWeakTable<object, State> States = new ConditionalWeakTable<object, State>();

		public static string T(string english)
			=> AppSettings.Current.Language == "pl" && Pl.TryGetValue(english, out string pl) ? pl : english;

		public static void Apply(Control root)
		{
			Translate(root, c => c.Text, (c, t) => c.Text = t);
			if (root is ListView lv)
				foreach (ColumnHeader h in lv.Columns)
					Translate(h, x => ((ColumnHeader)x).Text, (x, t) => ((ColumnHeader)x).Text = t);
			foreach (Control child in root.Controls) Apply(child);
		}

		private static void Translate<TItem>(TItem item, System.Func<TItem, string> get, System.Action<TItem, string> set)
			where TItem : class
		{
			string current = get(item);
			if (string.IsNullOrEmpty(current)) return;

			State st = States.GetValue(item, _ => new State { Original = current, Applied = current });
			if (current != st.Applied) // text was changed by app code - treat as the new original
				st.Original = current;

			string translated = T(st.Original);
			st.Applied = translated;
			if (translated != current) set(item, translated);
		}
	}
}
