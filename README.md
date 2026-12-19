# Sense and Serve

Three players run a restaurant as the Blind Waiter, Deaf Chef and Mute Manager. Coordinate orders with pings and emotes to meet each restaurant's three-day revenue target.

## Opening the project

1. Install Unity **6000.3.19f1** through Unity Hub. Keep Git available on your PATH for the Photon Fusion Physics package. Install Blender to import the character source files.
2. Open the repository root in Unity Hub and let Unity restore packages and import assets.
3. For multiplayer, enter your Fusion App ID in Photon Fusion's **PhotonAppSettings**. Use the same ID on all clients.
4. For voice chat, connect to a Unity Cloud project with Authentication and Vivox enabled. Configure Vivox in Project Settings. Photon app settings and Vivox credentials stay local.
5. Open `Assets/Scenes/MainMenu.unity` and enter Play mode. Use three clients to exercise all roles.

## Verification

Save your work before running **SenseAndServe → Run Deep Runtime Verification Harness**. The harness opens the gameplay scenes and reports 15 checks in the Console. Test live networking and voice with separate clients.
