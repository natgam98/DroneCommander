# DroneCommander

Unity project. Editor version: 6000.3.28f1 (see `ProjectSettings/ProjectVersion.txt`).
Render pipeline: URP 17.3.0. Input: Input System 1.20.1. Packages are listed in `Packages/manifest.json`.

## Working rules

1. **Small changes, one at a time.** Make one focused change per step. Before making each change, explain what it is and why. Do not bundle unrelated edits together.
2. **Show the diff before every commit.** Run `git diff` (and `git status` for new or deleted files), show it to the user, and wait for approval before committing.
3. **British spelling** in all prose, comments, commit messages and docs (colour, behaviour, initialise, optimise, centre). Leave Unity and C# API identifiers as they are (`Color`, `Initialize`).
4. **Never read or print `.env` files**, or any other file that holds secrets. Do not `cat`, `Read`, `grep` or echo them, and do not commit them.
5. **Don't guess package APIs.** Before using a package's API, check the installed version's docs or source:
   - Package source: `Library/PackageCache/<package-name>@<hash>/` (the version is in `Packages/packages-lock.json`).
   - Many packages ship docs in a `Documentation~/` folder inside the package.
   - For engine APIs, use the scripting reference for Unity 6000.3.

## Project notes

- Do not commit `Library/`, `Temp/`, `Obj/`, `Build/`, `Logs/` or `UserSettings/`. These are already in `.gitignore`.
- Unity changes `.asset` files in `ProjectSettings/` and `Assets/Settings/` when it upgrades or re-saves them. Explain these changes to the user before committing them; don't commit them without comment.
- Keep the project unlinked from Unity Cloud; don't commit `cloudProjectId` or `organizationId`. The repo may become public.
- Never push main or any branch other than release to the public remote; public only receives release commits and v* tags.
