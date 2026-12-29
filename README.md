# MultiCraft (Windows + Prism Launcher)
1. Upload the CONTENTS of this folder to a new GitHub repo (keep `.github`).
2. Actions tab > build > wait for green > download the MultiCraft artifact and unzip it.
3. Open Prism Launcher (with your Minecraft account added), then MultiCraft.exe.
4. Choose a number, press Launch, pick your template instance folder.

Instances are copied to mc-1, mc-2, ... (shown as 1, 2, ...). Names are saved in accounts.json,
so instance 7 always gets the same name. Windows are hidden once ready; double-click to open one.

Public server: copy the mc... code shown in the app into your server's MOTD (`motd=` in server.properties,
with no colour codes inside the code), restart the server, then join. You can remove it after the event.
Keep secret.txt private. Without the code, instances only stay on singleplayer, localhost or LAN.

For your server set
`online-mode=false` in server.properties, turn the whitelist on, and don't expose it to the internet.
Each instance needs roughly 0.5-1 GB of RAM, so 20 instances is a lot.
