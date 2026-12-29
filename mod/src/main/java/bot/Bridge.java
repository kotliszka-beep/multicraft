
package bot;

import java.io.*;
import java.net.*;
import java.nio.file.*;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;

import net.fabricmc.api.ClientModInitializer;
import net.fabricmc.loader.api.FabricLoader;
import net.minecraft.client.MinecraftClient;

public class Bridge implements ClientModInitializer {

    static String tag = "";

    public void onInitializeClient() {
        Path id = FabricLoader.getInstance().getGameDir().resolve("bot.txt");

        if (!Files.exists(id)) return;

        try {
            byte[] d = MessageDigest.getInstance("SHA-256")
                .digest(Files.readAllLines(id).get(1).trim()
                .getBytes(StandardCharsets.UTF_8));

            tag = "mc" + java.util.HexFormat.of()
                .formatHex(d).substring(0, 16);

        } catch (Exception e) {
            return;
        }

        daemon(() -> {
            while (true) {
                try (Socket s = new Socket("127.0.0.1", 25599)) {

                    new PrintStream(s.getOutputStream(), true)
                        .println(Files.readAllLines(id).get(0).trim()
                        + " " + ProcessHandle.current().pid());

                    var in = new BufferedReader(
                        new InputStreamReader(s.getInputStream(), "UTF-8")
                    );

                    String line;

                    while ((line = in.readLine()) != null) {
                        send(line);
                    }

                } catch (IOException ignored) {}

                sleep(2000);
            }
        });
    }

    // No MOTD verification or server whitelist.
    static Boolean allowed(MinecraftClient c) {
        return true;
    }

    static void send(String msg) {
        MinecraftClient c = MinecraftClient.getInstance();

        c.execute(() -> {
            var h = c.getNetworkHandler();

            if (h == null || !Boolean.TRUE.equals(allowed(c))) return;

            String m = msg.length() > 256
                ? msg.substring(0, 256)
                : msg;

            if (m.startsWith("/")) {
                h.sendChatCommand(m.substring(1));
            } else {
                h.sendChatMessage(m);
            }
        });
    }

    static void daemon(Runnable r) {
        Thread t = new Thread(r);
        t.setDaemon(true);
        t.start();
    }

    static void sleep(long ms) {
        try {
            Thread.sleep(ms);
        } catch (InterruptedException ignored) {}
    }
}
