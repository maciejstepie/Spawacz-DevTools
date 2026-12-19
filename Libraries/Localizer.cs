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
			["Assistant settings"] = "Ustawienia asystenta",
			["Assistant logs"] = "Logi asystenta",
			["Monitor your local assistant services"] = "Monitoruj lokalne usługi asystenta",
			["Updates every 2 seconds"] = "Aktualizacja co 2 sekundy",
			["Node output from this DevTools session."] = "Logi Node z bieżącej sesji DevTools.",
			["Backend output from this DevTools session."] = "Logi backendu z bieżącej sesji DevTools.",
			["Ollama log file"] = "Plik logu Ollama",
			["No Node output yet."] = "Brak logów Node.",
			["No backend output yet."] = "Brak logów backendu.",
			["The Ollama log file is empty."] = "Plik logu Ollama jest pusty.",
			["Ollama log file not found. Ollama may use another log location."] = "Nie znaleziono pliku logu Ollama. Ollama może używać innej lokalizacji.",
			["Could not read the Ollama log file:"] = "Nie można odczytać pliku logu Ollama:",
			["Cancel"] = "Anuluj",
			["Frontend port"] = "Port interfejsu",
			["Could not save settings"] = "Nie można zapisać ustawień",
			["The frontend port must differ from the backend port."] = "Port interfejsu musi być inny niż port backendu.",
			["Restart DevTools to apply the assistant port."] = "Uruchom DevTools ponownie, aby zastosować port asystenta.",
			["Restart DevTools to apply assistant settings."] = "Uruchom DevTools ponownie, aby zastosować ustawienia asystenta.",
			["Enable global push-to-talk"] = "Włącz globalny skrót rozmowy",
			["Enable continuous listening"] = "Włącz ciągłe nasłuchiwanie",
			["Require a wake phrase"] = "Wymagaj frazy aktywacyjnej",
			["Listening works only while the browser page is open."] = "Nasłuchiwanie działa tylko przy otwartej stronie.",
			["Enter a wake phrase containing a letter or number."] = "Wpisz frazę aktywacyjną zawierającą literę lub cyfrę.",
			["Default chat preset"] = "Domyślny styl rozmowy",
			["Global system prompt"] = "Globalna instrukcja systemowa",
			["Save assistant diagnostic logs"] = "Zapisuj logi diagnostyczne asystenta",
			["Logs contain transcripts, prompts and answers, but no audio."] = "Logi zawierają transkrypcje, instrukcje i odpowiedzi, ale nie dźwięk.",
			["Open Spawacz DevTools"] = "Otwórz Spawacz DevTools",
			["PowerShell history cleaner"] = "Czyszczenie historii PowerShell",
			["Downloader"] = "Pobieranie plików",
			["Base64 converter"] = "Konwerter Base64",
			["AI assistant"] = "Asystent AI",
			["Manage your local assistant"] = "Zarządzaj lokalnym asystentem",
			["Service status"] = "Stan usług",
			["Start"] = "Uruchom",
			["Stop"] = "Zatrzymaj",
			["Restart"] = "Restart",
			["Open in browser"] = "Otwórz w przeglądarce",
			["Could not control AI assistant"] = "Nie można zmienić stanu asystenta AI",
			["Prefer NVIDIA CUDA for speech recognition"] = "Preferuj NVIDIA CUDA do rozpoznawania mowy",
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
