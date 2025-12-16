# Vibe Coding Starter Kit

> Template only — not part of solution/build. This directory contains templates, policies and guidance for creating projects in this monorepo; it is not included in the root build or solution.

Újrahasználható keretrendszer AI-asszisztált fejlesztéshez (Vibe Coding).

## Mi ez?

Strukturált kontextuskezelés és nyomon követhető döntéshozatal AI coding assistants (Copilot, Augment, Cursor, stb.) használatakor.

## Struktúra

```
vc-starter-kit/
├── .github/
│   └── copilot-instructions.md     # ADAPTÁLANDÓ: projekt guardrails
│
├── docs/
│   ├── DEVELOPING.md               # ADAPTÁLANDÓ: backlog + code style
│   │
│   ├── prompts/                    # Prompt sablonok
│   │   ├── Feature-Create.txt      # Új feature indítása
│   │   ├── Feature-Continue.txt    # Feature folytatása
│   │   ├── Bug-Fix.txt             # Bug javítás
│   │   └── Refactor.txt            # Refaktorálás
│   │
│   ├── templates/                  # Fájl sablonok
│   │   ├── NOTES-template.md       # Feature dokumentáció sablon
│   │   └── DEVELOPING-template.md  # Projekt DEVELOPING.md sablon
│   │
│   └── features/                   # Feature dokumentációk helye
│       └── {branch-name}/
│           └── NOTES.md
│
└── README.md
```

## Használat új projektben

### 1. Kit másolása

```powershell
# Másold a kit tartalmát a projektedbe
cp -r vc-starter-kit/* your-project/
```

### 2. Adaptálás

1. **`.github/copilot-instructions.md`** - Projekt-specifikus guardrails
2. **`docs/DEVELOPING.md`** - A `templates/DEVELOPING-template.md` alapján

### 3. Feature indítása

1. Nyisd meg a `docs/prompts/Feature-Create.txt`-t
2. Töltsd ki a placeholdereket
3. Másold be az AI asszisztensnek

## Prompt típusok

| Prompt | Mikor használd |
|--------|----------------|
| `Feature-Create.txt` | Új feature kezdésekor |
| `Feature-Continue.txt` | Meglévő feature folytatásakor (új session) |
| `Bug-Fix.txt` | Bug javításkor |
| `Refactor.txt` | Kód refaktoráláskor |

## Workflow

Feature indítás -> Session napló frissítés -> Befejezés és Merge

## Filozófia

- **Lite megközelítés:** 1 NOTES.md / feature (nem 6 fájl)
- **Pragmatikus:** Csak komplexebb feature-eknél kötelező
- **Nyomon követhető:** Döntések és session-ök dokumentálva
- **Újrahasználható:** Bármely projektbe átvihető

