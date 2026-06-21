using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    [Header("Health UI")]
    public GameObject[] coracoes;
    public Sprite coracao_cheio;
    public Sprite coracao_vazio;

    [Header("Hunger UI")]
    public Slider barra_fome;

    [Header("Collectibles UI")]
    public TextMeshProUGUI texto_biscoitos;

    [Header("Objective UI")]
    public GameObject painel_objetivo;

    [Header("Oxygen UI")]
    public GameObject oxygenContainer;
    public Slider oxygenSlider;

    private bool _missionCuePlayed = false;

    private void Start()
    {
        if (GameManager.instance == null)
        {
            GameObject autoManager = new GameObject("GameManager (Auto-Spawned)");
            autoManager.AddComponent<GameManager>();
        }

        if (barra_fome != null && GameManager.instance != null)
        {
            barra_fome.minValue = 0;
            barra_fome.maxValue = GameManager.instance.fome_maxima;
        }

        GlobalCustomization gc = Resources.Load<GlobalCustomization>("GlobalCustomization");
        if (gc != null && gc.MainUIFont != null)
        {
            if (texto_biscoitos != null) texto_biscoitos.font = gc.MainUIFont;
        }

        // Failsafe: if the references were lost in the Inspector, find them automatically anywhere in the UI!
        if (oxygenContainer == null)
        {
            Transform[] allT = GetComponentsInChildren<Transform>(true);
            foreach (var t in allT)
            {
                if (t.name.Contains("OxygenContainer"))
                {
                    oxygenContainer = t.gameObject;
                    break;
                }
            }
        }
        
        if (oxygenSlider == null)
        {
            Slider[] allSliders = GetComponentsInChildren<Slider>(true);
            foreach (var s in allSliders)
            {
                if (s.name.Contains("Oxygen"))
                {
                    oxygenSlider = s;
                    break;
                }
            }
        }

        // Hide oxygen container initially
        if (oxygenContainer != null) oxygenContainer.SetActive(false);
        if (oxygenSlider != null) oxygenSlider.gameObject.SetActive(false);

        // Inject Oxygen UI into PlayerWalk since they are separate prefabs
        PlayerWalk player = Object.FindFirstObjectByType<PlayerWalk>();
        if (player != null)
        {
            player.OxygenUIContainer = oxygenContainer;
            player.OxygenSlider = oxygenSlider;
        }
    }

    private void Update()
    {
        if (GameManager.instance == null) return;

        AtualizarCoracoes();
        AtualizarFome();
        AtualizarBiscoitos();
        AtualizarObjetivo();
    }

    private void AtualizarObjetivo()
    {
        if (painel_objetivo != null)
        {
            // If all 3 progression items have been internally marked by the GameManager, physically show the objective!
            bool checkDone = GameManager.instance.InvestigatedPicture && 
                             GameManager.instance.InvestigatedBlanket && 
                             GameManager.instance.InvestigatedSpilledDrink;

            if (painel_objetivo.activeSelf != checkDone)
            {
                painel_objetivo.SetActive(checkDone);
            }
        }
    }

    public void TriggerMissionCueIfReady()
    {
        if (_missionCuePlayed) return;

        bool pic = GameManager.instance.InvestigatedPicture;
        bool blanket = GameManager.instance.InvestigatedBlanket;
        bool drink = GameManager.instance.InvestigatedSpilledDrink;

        Debug.Log($"<color=cyan>UIManager: Checking Mission Status - Pic:{pic}, Couch:{blanket}, Spill:{drink}</color>");

        if (pic && blanket && drink)
        {
            // The most reliable way to find the player: Search for the script directly!
            PlayerWalk walk = Object.FindFirstObjectByType<PlayerWalk>();
            
            if (walk != null)
            {
                Debug.Log("<color=green>UIManager: FOUND PLAYER SCRIPT! Triggering Lightbulb!</color>");
                walk.TriggerMissionCue();
                _missionCuePlayed = true; 
            }
            else
            {
                Debug.LogError("UIManager: CRITICAL - Could not find any object with the PlayerWalk script in the scene!");
            }
        }
    }

    private void AtualizarCoracoes()
    {
        if (coracoes == null) return;
        for (int indice_vida = 0; indice_vida < coracoes.Length; indice_vida++)
        {
            if (coracoes[indice_vida] != null)
            {
                Image imagem_coracao = coracoes[indice_vida].GetComponent<Image>();
                if (imagem_coracao != null)
                {
                    if (indice_vida < GameManager.instance.vida)
                    {
                        imagem_coracao.enabled = true;
                        if (coracao_cheio != null) imagem_coracao.sprite = coracao_cheio;
                    }
                    else
                    {
                        if (coracao_vazio != null)
                        {
                            imagem_coracao.enabled = true;
                            imagem_coracao.sprite = coracao_vazio;
                        }
                        else
                        {
                            imagem_coracao.enabled = false; // Hide the heart if no empty sprite is assigned
                        }
                    }
                }
            }
        }
    }

    private void AtualizarFome()
    {
        if (barra_fome != null)
        {
            barra_fome.value = GameManager.instance.fome;
        }
    }

    private void AtualizarBiscoitos()
    {
        if (texto_biscoitos != null)
        {
            texto_biscoitos.text = GameManager.instance.biscoitos.ToString();
        }
    }
}