using UnityEngine;
using System.Collections.Generic;
using System.IO;
using TMPro;

public class ProductLoader : MonoBehaviour
{
    [System.Serializable]
    public class Product
    {
        public string SKU;
        public string Title;
        public string ImageFileName;
    }

    public string csvFileName = "final_jdsports_products_classified_with_filenames.csv";
    public GameObject displayObject; // Assign in Inspector (e.g. product box)
    public Renderer displayRenderer; // Assign the mesh renderer of the object
    public TMP_Text tooltipText;     // Assign to a TMP UI Text field (optional)

    private Dictionary<string, Product> productDict = new Dictionary<string, Product>();

    void Start()
    {
        LoadCSV();
    }

    public void ShowProductBySKU(string skuCode)
    {
        if (!productDict.ContainsKey(skuCode)) {
            Debug.LogWarning("SKU not found: " + skuCode);
            return;
        }

        Product product = productDict[skuCode];
        Texture2D tex = Resources.Load<Texture2D>("ProductImages/" + product.ImageFileName);
        if (tex != null && displayRenderer != null)
        {
            displayRenderer.material.mainTexture = tex;
        }

        if (tooltipText != null)
        {
            tooltipText.text = $"Title: {product.Title}\nSKU: {product.SKU}";
        }
    }

    void LoadCSV()
    {
        string path = Path.Combine(Application.streamingAssetsPath, csvFileName);
        if (!File.Exists(path))
        {
            Debug.LogError("CSV file not found at " + path);
            return;
        }

        string[] lines = File.ReadAllLines(path);
        for (int i = 1; i < lines.Length; i++) // skip header
        {
            string[] values = lines[i].Split(',');
            if (values.Length >= 3)
            {
                Product product = new Product
                {
                    SKU = values[0],
                    Title = values[1],
                    ImageFileName = values[values.Length - 1].Replace(".png", "").Trim()
                };
                productDict[product.SKU.ToLower()] = product;
            }
        }

        Debug.Log("Loaded " + productDict.Count + " products");
    }
}
