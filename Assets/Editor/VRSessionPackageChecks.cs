using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MemPalaceLLM.Editor
{
    public static class VRSessionPackageChecks
    {
        [MenuItem("Tools/Memory Palace/Check VR Session Package Encoding")]
        public static void Run()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Run outside Play Mode.");
            var method = typeof(MemoryPalaceExperimentController).GetMethod("ParseVRSessionPackageJson",
                BindingFlags.Static | BindingFlags.NonPublic);
            var parse = (Func<string, VRSessionPackage>)Delegate.CreateDelegate(typeof(Func<string, VRSessionPackage>), method);
            var fixture = new VRSessionPackage
            {
                packageVersion = "encoding-test",
                sessionId = "SYNTHETIC-ENCODING-CHECK",
                participantId = "P-DEMO",
                roomSpec = new RoomSpecDefinition
                {
                    roomId = "demo_room", roomName = "Demo room",
                    anchors = new List<AnchorDefinition> { new AnchorDefinition { id = "desk", label = "Desk", scale = Vector3.one } }
                },
                storySession = new StorySessionData { fullStory = "A pájaro by the desk. 中文・日本語 \uFEFF preserved inside the story." },
                mnemonicItems = new List<MnemonicItemData>
                {
                    new MnemonicItemData { word = "pájaro", meaning = "bird", anchorId = "desk", anchorLabel = "Desk" }
                }
            };
            var json = JsonUtility.ToJson(fixture);
            var bomText = "\uFEFF" + json;
            string localText;
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(bomText)))
            using (var reader = new StreamReader(stream, Encoding.UTF8, true)) localText = reader.ReadToEnd();
            var variants = new[] { json, bomText, "\r\n  " + json, "\uFEFF\r\n  " + json,
                Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(bomText)), localText };
            var checks = 0;
            foreach (var variant in variants)
            {
                var parsed = parse(variant);
                if (parsed == null || JsonUtility.ToJson(parsed) != json)
                    throw new InvalidOperationException("Package content changed during BOM-compatible parsing.");
                checks++;
            }
            foreach (var invalid in new[] { "<html>not JSON</html>", "\uFEFF{\"sessionId\": }" })
            {
                var rejected = false;
                try { parse(invalid); }
                catch (ArgumentException) { rejected = true; }
                if (!rejected) throw new InvalidOperationException("Malformed input was accepted.");
                checks++;
            }
            if (parse("\uFEFF") != null) throw new InvalidOperationException("BOM-only input should not produce a session.");
            checks++;
            Debug.Log("VR SESSION PACKAGE ENCODING CHECK PASSED: " + checks + "; synthetic data only, no session writes or XR initialization.");
        }

        public static void RunBatch()
        {
            try { Run(); EditorApplication.Exit(0); }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }
}
