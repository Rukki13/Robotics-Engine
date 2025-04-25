using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static ConfigurationUtillity;
[ExecuteInEditMode]
public class TestConfigLoad : MonoBehaviour
{
    public static TestConfigLoad main;
    public bool load;
    public SerializedTransform config;

    public UIConfigCard cardPrefab;
    public UIConfigReferenceField referenceField;
    public UIConfigStringField stringField;

    public RectTransform content;


    public List<UIConfigCard> cards;
    private void Awake() {
        main = this;
    }
    // Start is called before the first frame update
    void Start()
    {
        main = this;

    }

    // Update is called once per frame
    void Update()
    {
        main = this;

        if (load) {
            load = false;
            StartCoroutine(LoadConfig());
        }
        if (DEBUG_LoadConfiguration) {
            DEBUG_LoadConfiguration = false;
            LoadConfiguration(ConfigurationUtillity.DeserializeConfiguration(DEBUG_Configuration));
        }
    }
    public bool DEBUG_LoadConfiguration;
    public string DEBUG_Configuration;

    public IEnumerator LoadConfig() {
        yield return AgvClient.main.GetConfiguration(delegate (bool success, SerializedTransform config) {
            this.config = config;

            config.Instantiate(null);
            var components = config.GatherComponents();
            for (int i = 0; i < components.Count; i++) {
                if (components[i].configurable) {
                    var card = Instantiate(cardPrefab, content);
                    card.Initialize(components[i]);
                    cards.Add(card);
                }
            }
        });
    }

    public void LoadConfiguration(SerializedTransform config) {
        for (int i = 0; i < cards.Count; i++) {
            if (Application.isPlaying) {
                Destroy(cards[i].gameObject);
            } else {
                DestroyImmediate(cards[i].gameObject);
            }
        }
        cards.Clear();


        this.config = config;
        var components = config.GatherComponents();
        for (int i = 0; i < components.Count; i++) {
            var card = Instantiate(cardPrefab, content);
            card.Initialize(components[i]);
            cards.Add(card);
        }
    }
}
