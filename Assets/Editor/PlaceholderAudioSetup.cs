using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

//Tools > Audio > Wire Placeholder Audio Into Prefabs
//Adds the audio components to the prefabs (never to scenes) and fills in the placeholder clips from Assets/Audio/Placeholder.
//Safe to run again: it only fills clip slots that are still empty, so real sounds assigned later are never replaced
public static class PlaceholderAudioSetup
{
    private const string AudioRoot = "Assets/Audio/Placeholder/";
    private const string GameAudioPath = "Assets/Prefabs/Audio/GameAudio.prefab";

    private static int changes;

    [MenuItem("Tools/Audio/Wire Placeholder Audio Into Prefabs")]
    public static void Run()
    {
        changes = 0;
        ConfigureMusicImport("Music/music_gameplay_loop.wav");
        ConfigureMusicImport("Music/music_title_loop.wav");

        GameObject gameAudio = CreateOrUpdateGameAudioPrefab();

        EditPrefab("Assets/Prefabs/Player.prefab", root =>
        {
            PlayerController player = root.GetComponentInChildren<PlayerController>(true);
            if (player == null) throw new Exception("no PlayerController");

            AddSource(player.gameObject, 0f);
            SerializedObject so = new SerializedObject(AddOnce<PlayerAudio>(player.gameObject));
            SetCue(so, "footsteps", 0.5f, "Player/footstep_01", "Player/footstep_02", "Player/footstep_03", "Player/footstep_04");
            SetCue(so, "jump", 0.5f, "Player/jump");
            SetCue(so, "land", 0.7f, "Player/land");
            SetCue(so, "throwSound", 0.6f, "Player/throw");
            so.ApplyModifiedPropertiesWithoutUndo();

            NestGameAudio(root, gameAudio, null);
        });

        EditPrefab("Assets/Prefabs/UI/UICanvas.prefab", root => NestGameAudio(root, gameAudio, Clip("Music/music_title_loop")));

        EditPrefab("Assets/Prefabs/TEMP/MockTable.prefab", root =>
        {
            AddSource(root, 0f);
            SerializedObject so = new SerializedObject(AddOnce<CraftingAudio>(root));
            SetCue(so, "ingredientAdded", 0.8f, "Crafting/ingredient_plop");
            SetCue(so, "stepCompleted", 0.7f, "Crafting/step_complete");
            SetCue(so, "candyFinished", 0.8f, "Crafting/candy_finished");
            SetCue(so, "spill", 0.8f, "Crafting/spill");
            SetClip(so, "stirLoop", "Crafting/stir_loop");
            SetClip(so, "pourLoop", "Crafting/pour_loop");
            so.ApplyModifiedPropertiesWithoutUndo();
        });

        foreach (string path in new[] { "Assets/Prefabs/UI/DialogueCanvas.prefab", "Assets/Prefabs/TEMP/DialogueManager.prefab" })
        {
            EditPrefab(path, root =>
            {
                DialogueManager manager = root.GetComponentInChildren<DialogueManager>(true);
                if (manager == null) throw new Exception("no DialogueManager");

                AddSource(manager.gameObject, 0f);
                SerializedObject so = new SerializedObject(AddOnce<DialogueAudio>(manager.gameObject));
                SetCue(so, "typingBlip", 0.5f, "Dialogue/dialogue_blip_01", "Dialogue/dialogue_blip_02", "Dialogue/dialogue_blip_03");
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        EditPrefab("Assets/Prefabs/GuardTest.prefab", root =>
        {
            GuardDetection guard = root.GetComponentInChildren<GuardDetection>(true);
            if (guard == null) throw new Exception("no GuardDetection");

            AddSource(guard.gameObject, 1f);
            SerializedObject so = new SerializedObject(AddOnce<GuardAudio>(guard.gameObject));
            SetCue(so, "suspicious", 0.7f, "Guard/guard_suspicious");
            SetCue(so, "spotted", 0.9f, "Guard/guard_spotted");
            SetCue(so, "heardNoise", 0.7f, "Guard/guard_heard_noise");
            so.ApplyModifiedPropertiesWithoutUndo();
        });

        EditPrefab("Assets/Prefabs/Rock.prefab", root =>
        {
            Rock rock = root.GetComponentInChildren<Rock>(true);
            if (rock == null) throw new Exception("no Rock");

            SerializedObject so = new SerializedObject(rock);
            SetClips(so.FindProperty("shatterClips"), "Rock/rock_shatter_01", "Rock/rock_shatter_02");
            so.ApplyModifiedPropertiesWithoutUndo();
        });

        AssetDatabase.SaveAssets();
        Debug.Log($"PLACEHOLDER AUDIO SETUP - done, {changes} change(s) made");
    }

    private static GameObject CreateOrUpdateGameAudioPrefab()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(GameAudioPath) == null)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Audio")) AssetDatabase.CreateFolder("Assets/Prefabs", "Audio");
            GameObject temp = new GameObject("GameAudio");
            PrefabUtility.SaveAsPrefabAsset(temp, GameAudioPath);
            Object.DestroyImmediate(temp);
            changes++;
        }

        EditPrefab(GameAudioPath, root =>
        {
            //The shared one-shot source goes first so GameEventAudio and UISounds pick it up rather than the music's own source
            AddSource(root, 0f);

            MusicPlayer music = AddOnce<MusicPlayer>(root);
            SerializedObject musicSo = new SerializedObject(music);
            SetClip(musicSo, "music", "Music/music_gameplay_loop");
            musicSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject events = new SerializedObject(AddOnce<GameEventAudio>(root));
            SetCue(events, "newDay", 0.7f, "GameEvents/new_day");
            SetCue(events, "moneyGained", 0.7f, "GameEvents/money_gained");
            SetCue(events, "moneySpent", 0.6f, "GameEvents/money_spent");
            SetCue(events, "win", 0.9f, "GameEvents/win");
            SetCue(events, "lose", 0.9f, "GameEvents/lose");
            SerializedProperty musicRef = events.FindProperty("music");
            if (musicRef.objectReferenceValue == null) { musicRef.objectReferenceValue = music; changes++; }
            //Musical stings sound wrong detuned
            foreach (string cue in new[] { "newDay", "win", "lose" }) events.FindProperty(cue + ".pitchRange").vector2Value = Vector2.one;
            events.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject ui = new SerializedObject(AddOnce<UISounds>(root));
            SetCue(ui, "hover", 0.4f, "UI/ui_hover");
            SetCue(ui, "click", 0.7f, "UI/ui_click");
            ui.ApplyModifiedPropertiesWithoutUndo();
        });

        return AssetDatabase.LoadAssetAtPath<GameObject>(GameAudioPath);
    }

    //Puts a GameAudio instance under the prefab root. musicOverride swaps the track (e.g. title music), null keeps the default
    private static void NestGameAudio(GameObject root, GameObject gameAudio, AudioClip musicOverride)
    {
        Transform existing = root.transform.Find("GameAudio");
        GameObject instance = existing != null
            ? existing.gameObject
            : (GameObject)PrefabUtility.InstantiatePrefab(gameAudio, root.transform);
        if (existing == null) changes++;

        if (musicOverride == null) return;

        SerializedObject so = new SerializedObject(instance.GetComponent<MusicPlayer>());
        SerializedProperty music = so.FindProperty("music");
        AudioClip defaultMusic = Clip("Music/music_gameplay_loop");
        if (music.objectReferenceValue == null || music.objectReferenceValue == defaultMusic)
        {
            music.objectReferenceValue = musicOverride;
            so.ApplyModifiedPropertiesWithoutUndo();
            changes++;
        }
    }

    private static void EditPrefab(string path, Action<GameObject> edit)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
        {
            Debug.LogWarning("PLACEHOLDER AUDIO SETUP - prefab not found, skipped: " + path);
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            int before = changes;
            edit(root);
            if (changes != before) PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        catch (Exception e)
        {
            Debug.LogError($"PLACEHOLDER AUDIO SETUP - skipped {path}: {e.Message}");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static T AddOnce<T>(GameObject go) where T : Component
    {
        T existing = go.GetComponent<T>();
        if (existing != null) return existing;
        changes++;
        return go.AddComponent<T>();
    }

    private static void AddSource(GameObject go, float spatialBlend)
    {
        if (go.GetComponent<AudioSource>() != null) return;

        AudioSource source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = spatialBlend;
        changes++;
    }

    private static AudioClip Clip(string name)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioRoot + name + ".wav");
        if (clip == null) Debug.LogWarning("PLACEHOLDER AUDIO SETUP - missing clip: " + AudioRoot + name + ".wav");
        return clip;
    }

    private static void SetCue(SerializedObject so, string cue, float volume, params string[] clipNames)
    {
        if (SetClips(so.FindProperty(cue + ".clips"), clipNames)) so.FindProperty(cue + ".volume").floatValue = volume;
    }

    //Only fills an empty list
    private static bool SetClips(SerializedProperty list, params string[] clipNames)
    {
        for (int i = 0; i < list.arraySize; i++)
        {
            if (list.GetArrayElementAtIndex(i).objectReferenceValue != null) return false;
        }

        list.arraySize = clipNames.Length;
        for (int i = 0; i < clipNames.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = Clip(clipNames[i]);
        changes++;
        return true;
    }

    private static void SetClip(SerializedObject so, string field, string clipName)
    {
        SerializedProperty prop = so.FindProperty(field);
        if (prop.objectReferenceValue != null) return;
        prop.objectReferenceValue = Clip(clipName);
        changes++;
    }

    private static void ConfigureMusicImport(string name)
    {
        AudioImporter importer = AssetImporter.GetAtPath(AudioRoot + name) as AudioImporter;
        if (importer == null) return;

        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        if (settings.loadType == AudioClipLoadType.Streaming) return;

        settings.loadType = AudioClipLoadType.Streaming;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
        changes++;
    }
}
