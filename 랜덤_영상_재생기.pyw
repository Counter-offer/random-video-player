import os
import json
import random
import subprocess
import tempfile
import tkinter as tk
from pathlib import Path
from tkinter import filedialog, messagebox, ttk
import winreg


VIDEO_EXTENSIONS = {
    ".3gp", ".avi", ".m2ts", ".m4v", ".mkv", ".mov", ".mp4",
    ".mpeg", ".mpg", ".mts", ".ts", ".webm", ".wmv",
}
MAX_RECENT_FOLDERS = 8


class RandomVideoPlayer:
    def __init__(self, root):
        self.root = root
        self.root.title("랜덤 영상 재생기")
        self.folder = tk.StringVar()
        self.count = tk.StringVar(value="1")
        self.include_subfolders = tk.BooleanVar(value=False)
        self.prevent_repeats = tk.BooleanVar(value=True)
        self.files = []
        self.selected = []
        self.recent_folders = self._load_recent_folders()
        self.draw_history = self._load_draw_history()
        if self.recent_folders:
            self.folder.set(self.recent_folders[0])
        self._build_ui()
        if self.folder.get():
            self.refresh_files(show_messages=False)

    def _build_ui(self):
        self.colors = {
            "bg": "#10131A",
            "surface": "#191E28",
            "surface2": "#222936",
            "field": "#131821",
            "border": "#303847",
            "text": "#F2F4F8",
            "muted": "#9AA5B5",
            "accent": "#8B6CFF",
            "accent_hover": "#7654F6",
            "teal": "#5DE0C2",
        }
        self.root.title("랜덤 영상 플레이어")
        self.root.geometry("800x690")
        self.root.minsize(660, 590)
        self.root.configure(bg=self.colors["bg"])

        style = ttk.Style(self.root)
        style.theme_use("clam")
        style.configure("App.TFrame", background=self.colors["bg"])
        style.configure("Card.TFrame", background=self.colors["surface"])
        style.configure("App.TLabel", background=self.colors["bg"], foreground=self.colors["text"], font=("Segoe UI", 10))
        style.configure("Muted.TLabel", background=self.colors["bg"], foreground=self.colors["muted"], font=("Segoe UI", 9))
        style.configure("Card.TLabel", background=self.colors["surface"], foreground=self.colors["text"], font=("Segoe UI", 10))
        style.configure("CardMuted.TLabel", background=self.colors["surface"], foreground=self.colors["muted"], font=("Segoe UI", 9))
        style.configure("Eyebrow.TLabel", background=self.colors["bg"], foreground=self.colors["teal"], font=("Segoe UI", 9, "bold"))
        style.configure("Title.TLabel", background=self.colors["bg"], foreground=self.colors["text"], font=("Segoe UI", 22, "bold"))
        style.configure("TEntry", fieldbackground=self.colors["field"], foreground=self.colors["text"], insertcolor=self.colors["text"], bordercolor=self.colors["border"], padding=(10, 9))
        style.configure("TCombobox", fieldbackground=self.colors["field"], background=self.colors["surface2"], foreground=self.colors["text"], arrowcolor=self.colors["muted"], bordercolor=self.colors["border"], padding=(8, 8))
        style.map("TCombobox", fieldbackground=[("readonly", self.colors["field"])], foreground=[("readonly", self.colors["text"])])
        style.configure("TSpinbox", fieldbackground=self.colors["field"], foreground=self.colors["text"], arrowcolor=self.colors["muted"], bordercolor=self.colors["border"], padding=(7, 7))
        style.configure("TCheckbutton", background=self.colors["surface"], foreground=self.colors["text"], font=("Segoe UI", 10))
        style.map("TCheckbutton", background=[("active", self.colors["surface"])], foreground=[("disabled", self.colors["muted"])])
        style.configure("TButton", background=self.colors["surface2"], foreground=self.colors["text"], borderwidth=0, padding=(12, 9), font=("Segoe UI", 9, "bold"))
        style.map("TButton", background=[("active", self.colors["border"])])
        style.configure("Accent.TButton", background=self.colors["accent"], foreground="#FFFFFF", borderwidth=0, padding=(17, 11), font=("Segoe UI", 10, "bold"))
        style.map("Accent.TButton", background=[("active", self.colors["accent_hover"])])
        style.configure("Vertical.TScrollbar", background=self.colors["surface2"], troughcolor=self.colors["surface"], bordercolor=self.colors["surface"], arrowcolor=self.colors["muted"])

        frame = ttk.Frame(self.root, style="App.TFrame", padding=(28, 22, 28, 22))
        frame.pack(fill="both", expand=True)
        frame.columnconfigure(0, weight=1)
        frame.rowconfigure(6, weight=1)

        ttk.Label(frame, text="PERSONAL VIDEO MIX", style="Eyebrow.TLabel").grid(row=0, column=0, sticky="w")
        ttk.Label(frame, text="랜덤 영상 플레이어", style="Title.TLabel").grid(row=1, column=0, sticky="w", pady=(3, 0))
        ttk.Label(frame, text="보고 싶은 만큼 골라서, 편향 없이 가볍게 재생해요.", style="Muted.TLabel").grid(row=2, column=0, sticky="w", pady=(3, 18))

        folder_card = tk.Frame(frame, bg=self.colors["surface"], padx=18, pady=15, highlightthickness=1, highlightbackground=self.colors["border"])
        folder_card.grid(row=3, column=0, sticky="ew", pady=(0, 12))
        folder_card.columnconfigure(0, weight=1)
        ttk.Label(folder_card, text="영상 폴더", style="Card.TLabel").grid(row=0, column=0, sticky="w")
        ttk.Label(folder_card, text="최근 경로는 오른쪽 메뉴에서 바로 선택할 수 있어요.", style="CardMuted.TLabel").grid(row=1, column=0, sticky="w", pady=(2, 10))
        folder_row = ttk.Frame(folder_card, style="Card.TFrame")
        folder_row.grid(row=2, column=0, sticky="ew")
        folder_row.columnconfigure(0, weight=1)
        self.folder_entry = ttk.Entry(folder_row, textvariable=self.folder)
        self.folder_entry.grid(row=0, column=0, sticky="ew")
        self.recent_combo = ttk.Combobox(folder_row, state="readonly", width=24, values=self.recent_folders)
        self.recent_combo.grid(row=0, column=1, padx=(8, 8))
        self.recent_combo.set("최근 경로")
        self.recent_combo.bind("<<ComboboxSelected>>", self.select_recent_folder)
        ttk.Button(folder_row, text="폴더 찾기", command=self.choose_folder).grid(row=0, column=2)

        settings_card = tk.Frame(frame, bg=self.colors["surface"], padx=18, pady=14, highlightthickness=1, highlightbackground=self.colors["border"])
        settings_card.grid(row=4, column=0, sticky="ew", pady=(0, 12))
        settings_card.columnconfigure(1, weight=1)
        ttk.Label(settings_card, text="재생 설정", style="Card.TLabel").grid(row=0, column=0, sticky="w", pady=(0, 12))
        ttk.Label(settings_card, text="개수", style="CardMuted.TLabel").grid(row=1, column=0, sticky="w")
        ttk.Spinbox(settings_card, from_=1, to=9999, width=7, textvariable=self.count).grid(row=1, column=1, sticky="w", padx=(10, 0))
        ttk.Checkbutton(settings_card, text="하위 폴더 포함", variable=self.include_subfolders).grid(row=1, column=2, sticky="e", padx=(12, 0))
        ttk.Button(settings_card, text="목록 새로고침", command=self.refresh_files).grid(row=1, column=3, sticky="e", padx=(8, 0))
        ttk.Separator(settings_card, orient="horizontal").grid(row=2, column=0, columnspan=4, sticky="ew", pady=13)
        ttk.Checkbutton(settings_card, text="중복 방지", variable=self.prevent_repeats).grid(row=3, column=0, sticky="w")
        ttk.Label(settings_card, text="폴더의 영상을 한 바퀴씩 둘러본 뒤 다시 반복해요.", style="CardMuted.TLabel").grid(row=3, column=1, columnspan=3, sticky="w", padx=(10, 0))

        list_header = ttk.Frame(frame, style="App.TFrame")
        list_header.grid(row=5, column=0, sticky="ew", pady=(3, 8))
        list_header.columnconfigure(0, weight=1)
        ttk.Label(list_header, text="이번에 재생할 영상", style="App.TLabel", font=("Segoe UI", 11, "bold")).grid(row=0, column=0, sticky="w")
        self.count_badge = tk.Label(list_header, text="0개", bg=self.colors["surface2"], fg=self.colors["teal"], font=("Segoe UI", 9, "bold"), padx=10, pady=4)
        self.count_badge.grid(row=0, column=1, sticky="e")

        list_card = tk.Frame(frame, bg=self.colors["surface"], padx=1, pady=1, highlightthickness=1, highlightbackground=self.colors["border"])
        list_card.grid(row=6, column=0, sticky="nsew")
        list_card.rowconfigure(0, weight=1)
        list_card.columnconfigure(0, weight=1)
        self.listbox = tk.Listbox(
            list_card, selectmode="browse", activestyle="none", relief="flat", borderwidth=0,
            bg=self.colors["surface"], fg=self.colors["text"], selectbackground="#393254",
            selectforeground="#FFFFFF", highlightthickness=0, font=("Segoe UI", 9),
            padx=13, pady=9, itemheight=27,
        )
        self.listbox.grid(row=0, column=0, sticky="nsew")
        scrollbar = ttk.Scrollbar(list_card, orient="vertical", command=self.listbox.yview, style="Vertical.TScrollbar")
        scrollbar.grid(row=0, column=1, sticky="ns")
        self.listbox.configure(yscrollcommand=scrollbar.set)

        footer = ttk.Frame(frame, style="App.TFrame")
        footer.grid(row=7, column=0, sticky="ew", pady=(12, 0))
        footer.columnconfigure(1, weight=1)
        self.status = tk.StringVar(value="폴더를 선택하면 영상 목록을 불러옵니다.")
        self.status_label = tk.Label(footer, textvariable=self.status, bg=self.colors["bg"], fg=self.colors["muted"], font=("Segoe UI", 9), anchor="w")
        self.status_label.grid(row=0, column=0, sticky="w")
        ttk.Button(footer, text="무작위로 다시 뽑기", command=self.pick_random).grid(row=0, column=2, sticky="e", padx=(8, 8))
        ttk.Button(footer, text="▶  선택한 영상 재생", command=self.play_selected, style="Accent.TButton").grid(row=0, column=3, sticky="e")

    def choose_folder(self):
        folder = filedialog.askdirectory(title="영상 폴더 선택")
        if folder:
            self.folder.set(folder)
            self.refresh_files()

    def select_recent_folder(self, _event=None):
        folder = self.recent_combo.get()
        if folder:
            self.folder.set(folder)
            self.refresh_files()

    def refresh_files(self, show_messages=True):
        folder = Path(self.folder.get()).expanduser()
        if not folder.is_dir():
            if show_messages:
                messagebox.showwarning("폴더 확인", "먼저 영상 폴더를 선택해 주세요.")
            self.files = []
            self.selected = []
            self.listbox.delete(0, tk.END)
            self.status.set("폴더를 찾을 수 없습니다. 경로를 확인해 주세요.")
            return
        self.folder.set(str(folder.resolve()))
        self._remember_folder(str(folder.resolve()))
        iterator = folder.rglob("*") if self.include_subfolders.get() else folder.iterdir()
        self.files = sorted(
            (path for path in iterator if path.is_file() and path.suffix.lower() in VIDEO_EXTENSIONS),
            key=lambda path: str(path).lower(),
        )
        self.selected = []
        self.listbox.delete(0, tk.END)
        self.count_badge.configure(text="0개")
        self.status.set(f"영상 파일 {len(self.files)}개를 찾았습니다.")
        if not self.files:
            if show_messages:
                messagebox.showinfo("영상 없음", "선택한 폴더에서 지원하는 영상 파일을 찾지 못했습니다.")

    @staticmethod
    def _settings_path():
        app_data = os.environ.get("APPDATA") or os.environ.get("LOCALAPPDATA") or os.environ.get("TEMP", ".")
        return Path(app_data) / "RandomVideoPlayer" / "settings.json"

    @classmethod
    def _load_recent_folders(cls):
        try:
            data = json.loads(cls._settings_path().read_text(encoding="utf-8"))
            folders = data.get("recent_folders", [])
            return [path for path in folders if isinstance(path, str) and Path(path).is_dir()][:MAX_RECENT_FOLDERS]
        except (OSError, ValueError, TypeError, AttributeError):
            return []

    def _remember_folder(self, folder):
        normalized = os.path.normcase(os.path.abspath(folder))
        self.recent_folders = [
            existing for existing in self.recent_folders
            if os.path.normcase(os.path.abspath(existing)) != normalized
        ]
        self.recent_folders.insert(0, folder)
        self.recent_folders = self.recent_folders[:MAX_RECENT_FOLDERS]
        try:
            settings_path = self._settings_path()
            settings_path.parent.mkdir(parents=True, exist_ok=True)
            settings_path.write_text(
                json.dumps({"recent_folders": self.recent_folders}, ensure_ascii=False, indent=2),
                encoding="utf-8",
            )
        except OSError:
            pass
        self.recent_combo.configure(values=self.recent_folders)
        self.recent_combo.set("최근 경로 선택")

    def _folder_history_key(self):
        return os.path.normcase(os.path.abspath(self.folder.get()))

    @classmethod
    def _load_draw_history(cls):
        try:
            data = json.loads((cls._settings_path().parent / "draw_history.json").read_text(encoding="utf-8"))
            if isinstance(data, dict):
                return {
                    folder: [path for path in paths if isinstance(path, str)]
                    for folder, paths in data.items()
                    if isinstance(folder, str) and isinstance(paths, list)
                }
        except (OSError, ValueError, TypeError, AttributeError):
            pass
        return {}

    def _save_draw_history(self):
        try:
            history_path = self._settings_path().parent / "draw_history.json"
            history_path.parent.mkdir(parents=True, exist_ok=True)
            history_path.write_text(
                json.dumps(self.draw_history, ensure_ascii=False, indent=2),
                encoding="utf-8",
            )
        except OSError:
            pass

    def pick_random(self):
        if not self.files:
            self.refresh_files()
            if not self.files:
                return
        try:
            requested = int(self.count.get())
            if requested < 1:
                raise ValueError
        except ValueError:
            messagebox.showwarning("개수 확인", "재생할 개수에 1 이상의 정수를 입력해 주세요.")
            return
        amount = min(requested, len(self.files))
        if self.prevent_repeats.get():
            history_key = self._folder_history_key()
            file_by_key = {os.path.normcase(str(path.resolve())): path for path in self.files}
            seen = set(self.draw_history.get(history_key, [])) & set(file_by_key)
            remaining = [path for key, path in file_by_key.items() if key not in seen]
            if not remaining:
                seen.clear()
                remaining = list(self.files)
            if len(remaining) >= amount:
                self.selected = random.sample(remaining, amount)
                seen.update(os.path.normcase(str(path.resolve())) for path in self.selected)
            else:
                self.selected = random.sample(remaining, len(remaining))
                selected_keys = {os.path.normcase(str(path.resolve())) for path in self.selected}
                next_cycle = [path for path in self.files if os.path.normcase(str(path.resolve())) not in selected_keys]
                extra = random.sample(next_cycle, amount - len(self.selected))
                self.selected.extend(extra)
                seen = {os.path.normcase(str(path.resolve())) for path in extra}
            self.draw_history[history_key] = sorted(seen)
            self._save_draw_history()
        else:
            self.selected = random.sample(self.files, amount)
        self.listbox.delete(0, tk.END)
        for path in self.selected:
            self.listbox.insert(tk.END, str(path))
        self.count_badge.configure(text=f"{len(self.selected)}개")
        note = f"{amount}개를 무작위로 선정했습니다."
        if self.prevent_repeats.get():
            note += " (중복 방지 기록을 저장했습니다.)"
        if amount < requested:
            note += f" (폴더에 있는 영상은 {len(self.files)}개입니다.)"
        self.status.set(note)

    def play_selected(self):
        if not self.selected:
            self.pick_random()
            if not self.selected:
                return
        potplayer = self._find_potplayer()
        try:
            if potplayer:
                playlist = self._write_playlist(self.selected)
                subprocess.Popen([potplayer, str(playlist)])
            else:
                for path in self.selected:
                    os.startfile(str(path))
            player_name = "팟플레이어" if potplayer else "Windows 기본 앱"
            self.status.set(f"{player_name}(으)로 영상 {len(self.selected)}개를 열었습니다.")
        except OSError as exc:
            messagebox.showerror("재생 오류", f"영상 재생기를 실행하지 못했습니다.\n\n{exc}")

    @staticmethod
    def _write_playlist(paths):
        playlist_dir = Path(tempfile.gettempdir()) / "RandomVideoPlayer"
        playlist_dir.mkdir(parents=True, exist_ok=True)
        handle = tempfile.NamedTemporaryFile(
            mode="w", encoding="utf-8-sig", suffix=".m3u8",
            prefix="playlist-", dir=playlist_dir, delete=False,
        )
        with handle:
            handle.write("#EXTM3U\n")
            for path in paths:
                handle.write(str(Path(path).resolve()) + "\n")
        return Path(handle.name)

    @staticmethod
    def _find_potplayer():
        candidates = [
            Path(os.environ.get("ProgramFiles", "C:/Program Files")) / "DAUM/PotPlayer/PotPlayerMini64.exe",
            Path(os.environ.get("ProgramFiles", "C:/Program Files")) / "DAUM/PotPlayer/PotPlayerMini.exe",
            Path(os.environ.get("ProgramFiles(x86)", "C:/Program Files (x86)")) / "DAUM/PotPlayer/PotPlayerMini.exe",
            Path(os.environ.get("ProgramFiles(x86)", "C:/Program Files (x86)")) / "DAUM/PotPlayer/PotPlayerMini64.exe",
            Path(os.environ.get("LOCALAPPDATA", "")) / "Programs/DAUM/PotPlayer/PotPlayerMini64.exe",
            Path(os.environ.get("LOCALAPPDATA", "")) / "Programs/DAUM/PotPlayer/PotPlayerMini.exe",
        ]
        for key in (winreg.HKEY_CURRENT_USER, winreg.HKEY_LOCAL_MACHINE):
            for subkey in (
                r"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\PotPlayerMini64.exe",
                r"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\PotPlayerMini.exe",
                r"SOFTWARE\DAUM\PotPlayer",
                r"SOFTWARE\WOW6432Node\DAUM\PotPlayer",
            ):
                try:
                    with winreg.OpenKey(key, subkey) as registry_key:
                        value, _ = winreg.QueryValueEx(registry_key, None)
                        candidates.insert(0, Path(value.strip('"')))
                except (FileNotFoundError, OSError):
                    pass
        for executable in ("PotPlayerMini64.exe", "PotPlayerMini.exe"):
            for directory in ("C:/Program Files/DAUM/PotPlayer", "C:/Program Files (x86)/DAUM/PotPlayer"):
                candidates.append(Path(directory) / executable)
        return next((str(path) for path in candidates if path.is_file()), None)


if __name__ == "__main__":
    root = tk.Tk()
    RandomVideoPlayer(root)
    root.mainloop()
