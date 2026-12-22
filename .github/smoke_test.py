"""Opens the app on a running Android emulator, walks through the main screens and saves screenshots.

Fails when the app crashes or an expected text does not appear.
Usage: python3 .github/smoke_test.py path/to/app.apk output-folder
"""
import pathlib
import re
import subprocess
import sys
import time
import xml.etree.ElementTree as ElementTree

PACKAGE = "com.companyname.mathguide"
apk, output = sys.argv[1], pathlib.Path(sys.argv[2])
output.mkdir(parents=True, exist_ok=True)


def adb(*arguments, check=True):
    return subprocess.run(["adb", *arguments], check=check, capture_output=True, timeout=300).stdout


def nodes():
    adb("shell", "uiautomator", "dump", "/sdcard/ui.xml", check=False)
    text = adb("exec-out", "cat", "/sdcard/ui.xml", check=False).decode("utf-8", "replace")
    try:
        return list(ElementTree.fromstring(text).iter("node"))
    except ElementTree.ParseError:
        return []


def find(text, timeout=40):
    """Waits for a node whose text or description starts with the text."""
    deadline = time.time() + timeout
    while time.time() < deadline:
        labels = [(label.casefold(), node) for node in nodes() for label in (node.get("text", ""), node.get("content-desc", ""))]
        matches = [(label, node) for label, node in labels if label.startswith(text.casefold())]
        if matches:
            # An exact label wins over a longer one, and a button over a title with the same text.
            return min(matches, key=lambda match: (len(match[0]), match[1].get("clickable") != "true"))[1]
        time.sleep(1)
    shot("failure")
    print("On screen:", [n.get("text") or n.get("content-desc") for n in nodes() if n.get("text") or n.get("content-desc")])
    (output / "logcat.txt").write_bytes(adb("logcat", "-d", "-b", "all", check=False))
    print(adb("logcat", "-d", "-b", "crash", check=False).decode("utf-8", "replace")[-6000:])
    print(adb("shell", "dumpsys", "activity", "exit-info", PACKAGE, check=False).decode("utf-8", "replace")[:3000])
    sys.exit(f"'{text}' did not appear")


def find_in_formula_view(text):
    """Like find. The web view sometimes reports no text to uiautomator until it is scrolled."""
    for _ in range(5):
        if any(node.get(name, "").startswith(text) for node in nodes() for name in ("text", "content-desc")):
            return
        adb("shell", "input", "swipe", "540", "1100", "540", "900", "300")
        time.sleep(2)
        adb("shell", "input", "swipe", "540", "900", "540", "1100", "300")
        time.sleep(2)
    find(text)


def tap(text):
    left, top, right, bottom = map(int, re.findall(r"\d+", find(text).get("bounds")))
    adb("shell", "input", "tap", str((left + right) // 2), str((top + bottom) // 2))
    time.sleep(2)


def fill(*values):
    """Types the values into the text fields of the current screen, from top to bottom."""
    for index, value in enumerate(values):
        field = [node for node in nodes() if node.get("class") == "android.widget.EditText"][index]
        left, top, right, bottom = map(int, re.findall(r"\d+", field.get("bounds")))
        adb("shell", "input", "tap", str((left + right) // 2), str((top + bottom) // 2))
        time.sleep(1)
        adb("shell", "input", "text", value)
        if b"mInputShown=true" in adb("shell", "dumpsys", "input_method"):
            adb("shell", "input", "keyevent", "KEYCODE_BACK")  # hides the keyboard
        time.sleep(1)


def shot(name):
    (output / f"{name}.png").write_bytes(adb("exec-out", "screencap", "-p"))


adb("install", "-r", apk)
adb("logcat", "-c", check=False)
adb("shell", "monkey", "-p", PACKAGE, "-c", "android.intent.category.LAUNCHER", "1")

find("Salam", timeout=120)
find("Buradan başla")
shot("1-home")

tap("Dərslər")
find("Ədədlər və hesab")
shot("2-lessons")
tap("Ədədlər və hesab")
tap("Adi kəsrlər")
find("Test həll et")
find_in_formula_view("Əsas xassə")
time.sleep(3)
shot("3-topic")

# The questions come in random order, so several visits show both answer buttons and the answer field.
for visit in range(1, 6):
    tap("Test həll et")
    find("Sual 1/3")
    time.sleep(3)
    shot(f"4-quiz-{visit}")
    adb("shell", "input", "keyevent", "KEYCODE_BACK")
    tap("Testdən çıx")
tap("Məsələlər")
tap("Hesabla")
tap("İpucu göstər")
tap("Həlli göstər")
find_in_formula_view("Addım-addım həll")
time.sleep(3)
shot("5-solution")
adb("shell", "input", "keyevent", "KEYCODE_BACK")
time.sleep(1)
adb("shell", "input", "keyevent", "KEYCODE_BACK")
time.sleep(1)
adb("shell", "input", "keyevent", "KEYCODE_BACK")
time.sleep(1)
adb("shell", "input", "keyevent", "KEYCODE_BACK")

tap("Testlər")
find("Uyğun məsələ")
shot("6-tests")
tap("Kalkulyator")
tap("Məsələn: 5x")
adb("shell", "input", "text", "5x=5x+1")
adb("shell", "input", "keyevent", "KEYCODE_ENTER")
find("Həlli yoxdur")
time.sleep(2)
shot("7-calculator")
tap("İnkişaf")
find("cavab")
shot("8-progress")

# Create an account, sign out and sign in again.
tap("Profil")
tap("Qeydiyyatdan keç")
find("Artıq hesabın var?")
fill("Test", "test@example.com", "secret1", "secret1")
tap("Qeydiyyatdan keç")
find("Şəxsi məlumat")
shot("9-profile")
adb("shell", "input", "swipe", "540", "1700", "540", "500", "300")  # the button is below the fold
time.sleep(2)
tap("Hesabdan çıx")
tap("Profil")
find("Hesabın yoxdur?")
fill("TEST@example.com", "secret1")
tap("Daxil ol")
find("Şəxsi məlumat")

print("All screens opened.")
