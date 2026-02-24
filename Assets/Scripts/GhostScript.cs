using UnityEngine;

public class GhostScript : MonoBehaviour
{
    public float activeTime = 0.5f; // Ekranda kalma süresi
    public float alphaSet = 0.8f;   // Başlangıç saydamlığı (1 tam görünür, 0 görünmez)
    
    private SpriteRenderer sr;
    private Color color;

    private void OnEnable()
    {
        sr = GetComponent<SpriteRenderer>();
        // Rengi ve saydamlığı ayarla
        color = sr.color;
        color.a = alphaSet;
        sr.color = color;
    }

    private void Update()
    {
        // Zamanla saydamlaştır
        color.a -= (alphaSet / activeTime) * Time.deltaTime;
        sr.color = color;

        // Tamamen görünmezse yok et
        if (color.a <= 0f)
        {
            Destroy(gameObject);
        }
    }

    // Oyuncunun o anki görüntüsünü kopyalamak için fonksiyon
    public void SetSprite(Sprite sprite, bool flipX, Vector3 scale)
    {
        sr = GetComponent<SpriteRenderer>(); // Garanti olsun diye tekrar alıyoruz
        sr.sprite = sprite;
        // Eğer karakterin Scale ile dönüyorsa Scale'i kopyala, FlipX kullanıyorsan onu kopyala
        // Senin kodunda Scale kullandığın için Scale'i alıyoruz:
        transform.localScale = scale; 
    }
}