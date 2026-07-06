using UnityEngine;
using Supabase;
using System.Threading.Tasks;

public class SupabaseManager : MonoBehaviour
{
    public static SupabaseManager Instance;

    [Header("Supabase")]
    [SerializeField] private string supabaseUrl;
    [SerializeField] private string supabaseKey;

    public string SupabaseUrl => supabaseUrl;
    public string SupabaseKey => supabaseKey;

    public Client Client { get; private set; }

    private async void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            await Init();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private async Task Init()
    {
        Client = new Client(supabaseUrl, supabaseKey);
        await Client.InitializeAsync();
        Debug.Log("🔥 Supabase conectado");
    }
}