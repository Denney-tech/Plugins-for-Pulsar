# Plugins for Pulsar

My plugins for Space Engineers as a list for [Pulsar](https://github.com/SpaceGT/Pulsar)'s plugin menu. Unofficial: not made or supported by
Keen Software House or by Pulsar.

| Plugin | Game | Needs |
|---|---|---|
| [SE Character Creator](https://github.com/Denney-tech/SE-Character-Creator) | Space Engineers 1 | a mod with characters made for it (not released yet) |
| [Hired Hands](https://github.com/Denney-tech/SE-HiredHands) | Space Engineers 1 | the Hired Hands mod; only for whoever hosts the world |

## Add it to Pulsar

Needs Pulsar 2.5.1 or newer. Pulsar hides its **Sources** button until it is started with `-sources`. To always have it, put this line in a
file `flags.txt` in Pulsar's own folder, the one with `Interim.exe` (create the file if there is none):

```
-sources
```

Then start the game, open **Plugins** and **Sources**. Under **Hubs** choose **Hub (Remote)**, click **+** and fill in:

| Field | Value |
|---|---|
| Name | `Denney-tech` |
| Repository | `Denney-tech/Plugins-for-Pulsar` |
| Revision | `se1` |

Click **Add**, then **Apply**. The plugins then appear under **Add plugin**.

The revision is the game's list. Pulsar can't tell the plugins of the two games apart, so each game has its own. There is none for Space
Engineers 2 yet.

## How it works

- `plugins.toml` names the plugins: the repository, and the Pulsar descriptor in it. To list another, add a line there.
- `update.py` copies each descriptor and fills in the newest commit on the repository's default branch that changed the plugin. Pulsar downloads
  that commit and compiles it.
- A GitHub Action runs it every two hours and publishes each list on the branch of its game. Whatever is merged in a plugin's default branch
  reaches players this way.
- If a plugin can't be read, the action fails and the lists stay as they were.

`tools/HubCheck` reads a list with the installed Pulsar's own code and compiles every plugin in it, without starting the game:

```powershell
dotnet run --project tools/HubCheck -c Release -f net10.0-windows -- PULSAR BIN64 Denney-tech/Plugins-for-Pulsar se1 build/check
```

`-f net48` does the same for Pulsar's Legacy.

## Licence

MIT, for this repository. Each plugin has its own.
