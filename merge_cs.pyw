from pathlib import Path

ROOT_DIR = Path(__file__).resolve().parent
OUTPUT_FILE = ROOT_DIR / "all_code.txt"

IGNORE_DIRS = {"bin", "obj", ".vs", ".git", "Properties"}
EXTENSIONS = {".cs", ".xml", ".json", ".csproj"}  # Нужные расширения


def merge_files():
    target_files = sorted(
        p for p in ROOT_DIR.rglob("*")
        if p.is_file() and p.suffix.lower() in EXTENSIONS
    )
    merged_count = 0

    with OUTPUT_FILE.open("w", encoding="utf-8") as out:
        for file_path in target_files:
            # Пропускаем сам выходной файл на случай, если добавишь .txt в EXTENSIONS
            if file_path == OUTPUT_FILE:
                continue

            relative_path = file_path.relative_to(ROOT_DIR)

            # Проверяем папки только внутри текущей директории
            if any(part in IGNORE_DIRS for part in relative_path.parts):
                continue

            try:
                content = file_path.read_text(encoding="utf-8-sig")
            except UnicodeDecodeError:
                content = file_path.read_text(encoding="cp1251")

            out.write(f"// {'=' * 70}\n")
            out.write(f"// FILE: {relative_path}\n")
            out.write(f"// {'=' * 70}\n\n")
            out.write(content.rstrip() + "\n\n\n")

            merged_count += 1

    print(f"Готово! Объединено файлов: {merged_count}")
    print(f"Результат сохранён в: {OUTPUT_FILE}")


if __name__ == "__main__":
    merge_files()
