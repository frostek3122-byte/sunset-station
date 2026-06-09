import re, json

SRC = r"Resources/Prototypes/_CorvaxGoob/tts-voices.yml"

# Read raw yaml and pull out (id, sex, speaker) triplets in document order.
text = open(SRC, encoding="utf-8").read()

entries = []
cur = {}
for line in text.splitlines():
    s = line.strip()
    if s.startswith("- type: ttsVoice"):
        if cur:
            entries.append(cur)
        cur = {}
    m = re.match(r"id:\s*(.+)$", s)
    if m: cur["id"] = m.group(1).strip()
    m = re.match(r"sex:\s*(.+)$", s)
    if m: cur["sex"] = m.group(1).strip()
    m = re.match(r"speaker:\s*(.+)$", s)
    if m: cur["speaker"] = m.group(1).strip()
if cur:
    entries.append(cur)

# Keep only complete entries that actually have a speaker.
entries = [e for e in entries if e.get("speaker") and e.get("id")]

# Supported backend voices.
DENIS, DMITRI, RUSLAN, IRINA = "denis", "dmitri", "ruslan", "irina"

# Heuristic: synthetic / robot / AI / announcer voices -> dmitri (treat as the
# "mechanical / non-standard" bucket). Matched against id + speaker (lowercased).
SYNTH_KEYS = [
    "glados", "wheatley", "announcer", "robot", "training_robot", "omnotron",
    "servo", "machine_spirit", "soundwave", "megatron", "optimusprime",
    "mission_control", "adjutant", "mechatassadar", "abathur", "glowtron",
    "robold", "silencer", "dictor", "overwatch", "overseer", "p3", "vort",
    "gman", "dragon", "alduin", "odahviing", "paarthurnax", "dva", "echo",
    "default", "narrator", "stories", "legends",
]

def is_synth(e):
    blob = (e["id"] + " " + e["speaker"]).lower()
    return any(k in blob for k in SYNTH_KEYS)

def target(e):
    if is_synth(e):
        return DMITRI
    sex = e.get("sex", "Male")
    if sex == "Male":
        return DENIS
    if sex == "Female":
        return IRINA
    return RUSLAN  # Unsexed / anything else

voices = {}
synth_list = []
seen = set()
dups = []
for e in entries:
    sp = e["speaker"]
    if sp in seen:
        dups.append(sp)
        continue
    seen.add(sp)
    t = target(e)
    voices[sp] = t
    if is_synth(e):
        synth_list.append((e["id"], sp, t))

config = {"voices": voices}

with open("tts_voices_config.json", "w", encoding="utf-8") as f:
    json.dump(config, f, ensure_ascii=False, indent=2)

# Stats
from collections import Counter
c = Counter(voices.values())
print(f"total speakers: {len(voices)} (parsed entries: {len(entries)}, dup speakers skipped: {len(dups)})")
print("distribution:", dict(c))
print(f"synthetic/robot/AI voices: {len(synth_list)}")
print("defaults: garithos ->", voices.get("garithos"),
      "| maiev ->", voices.get("maiev"),
      "| myron ->", voices.get("myron"))
print("\n-- synthetic list (id / speaker / mapped) --")
for i, (vid, sp, t) in enumerate(synth_list):
    print(f"{vid:24} {sp:36} -> {t}")
