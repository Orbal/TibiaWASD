using System.Text.Json;

namespace TibiaWASD;

public class KeyMapper
{
    private const string MappingFileName = "key_mappings.json";
    
    // Dictionary: Input Key (e.g., W) -> Target Key (e.g., NumpadUp)
    public Dictionary<Keys, Keys> Mappings { get; private set; } = new();

    public KeyMapper()
    {
        LoadMappings();
    }

    public void LoadMappings()
    {
        if (File.Exists(MappingFileName))
        {
            try
            {
                string json = File.ReadAllText(MappingFileName);
                var loaded = JsonSerializer.Deserialize<Dictionary<int, int>>(json);
                if (loaded != null)
                {
                    Mappings = loaded.ToDictionary(k => (Keys)k.Key, v => (Keys)v.Value);
                    return;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to load mappings: {ex.Message}");
            }
        }

        // Default Mappings if load fails or file doesn't exist
        SetDefaultMappings();
    }

    public void SaveMappings()
    {
        try
        {
            var serializable = Mappings.ToDictionary(k => (int)k.Key, v => (int)v.Value);
            string json = JsonSerializer.Serialize(serializable, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(MappingFileName, json);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to save mappings: {ex.Message}");
        }
    }

    private void SetDefaultMappings()
    {
        Mappings.Clear();
        // Q -> Numpad Home (7)
        Mappings[Keys.Q] = Keys.Home; 
        // W -> Numpad Up (8)
        Mappings[Keys.W] = Keys.Up;
        // E -> Numpad PgUp (9)
        Mappings[Keys.E] = Keys.PageUp;
        // A -> Numpad Left (4)
        Mappings[Keys.A] = Keys.Left;
        // D -> Numpad Right (6)
        Mappings[Keys.D] = Keys.Right;
        // Z -> Numpad End (1)
        Mappings[Keys.Z] = Keys.End;
        // S -> Numpad Down (2)
        Mappings[Keys.S] = Keys.Down;
        // C -> Numpad PgDn (3)
        Mappings[Keys.C] = Keys.PageDown;
        
        // 1-7 -> F1-F7
        Mappings[Keys.D1] = Keys.F1;
        Mappings[Keys.D2] = Keys.F2;
        Mappings[Keys.D3] = Keys.F3;
        Mappings[Keys.D4] = Keys.F4;
        Mappings[Keys.D5] = Keys.F5;
        Mappings[Keys.D6] = Keys.F6;
        Mappings[Keys.D7] = Keys.F7;
        
        // Add defaults for F8-F12? Maybe 8,9,0,-,=
        Mappings[Keys.D8] = Keys.F8;
        Mappings[Keys.D9] = Keys.F9;
        Mappings[Keys.D0] = Keys.F10;
        Mappings[Keys.OemMinus] = Keys.F11;
        Mappings[Keys.Oemplus] = Keys.F12;
    }

    public void UpdateMapping(Keys inputKey, Keys targetKey)
    {
        // Remove any existing mapping for this input key
        if (Mappings.ContainsKey(inputKey))
        {
            Mappings.Remove(inputKey);
        }

        // Also remove if any other key was mapped to this target? 
        // No, multiple keys can map to same target if desired.
        // But we might want to remove if the input key was used elsewhere?
        // For now, simple overwrite.
        
        Mappings[inputKey] = targetKey;
        SaveMappings();
    }
    
    public Keys? GetTargetKey(Keys inputKey)
    {
        if (Mappings.TryGetValue(inputKey, out Keys target))
        {
            return target;
        }
        return null;
    }
}
