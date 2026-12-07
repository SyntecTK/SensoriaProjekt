using System.Collections.Generic;
using UnityEngine;

public class ShelfBehaviour : MonoBehaviour
{
    [Header("Shelf Boost Settings")]
    [SerializeField] private float boostForce = 10f;
    private List<Rigidbody> shelfItems = new List<Rigidbody>();
    private bool boosted = false;

    private void Awake()
    {
        // GetComponentsInChildren also returns components on this GameObject - skip the shelf itself
        foreach(Rigidbody rb in GetComponentsInChildren<Rigidbody>())
        {
            if(rb.gameObject == gameObject) continue;
            shelfItems.Add(rb);
        }
    }

    private void BoostItems()
    {
        var parentRb = GetComponent<Rigidbody>();
        if (parentRb != null)
        {
            parentRb.isKinematic = false;

            //parentRb.AddForce(
            //parentRb.transform.right * boostForce * 5f + parentRb.transform.up * boostForce,
            //ForceMode.Impulse);
        }

        foreach (Rigidbody rb in shelfItems)
        {
            rb.isKinematic = false;
            rb.AddForce(
            rb.transform.right * boostForce * 5f + rb.transform.up * boostForce,
            ForceMode.Impulse);

            var destructible = rb.transform.GetComponent<Destructible>();
            if (destructible != null) destructible.IsBoosted = true;
        }

        shelfItems.Clear();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if(collision.gameObject.CompareTag("Player") && !boosted)
        {
            HandlePlayerImpact();
        }
    }
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !boosted)
        {
            HandlePlayerImpact();
        }
    }

    public void RemoveDestructible(Destructible destructible)
    {
        Rigidbody rb = destructible.GetComponent<Rigidbody>();
        if (rb != null)
        {
            shelfItems.Remove(rb);
        }
    }

    public void HandlePlayerImpact()
    {
        boosted = true;
        Debug.Log("Player collided with shelf");
        GameManager.Instance.IncreaseMayhemScore(10);

        if (shelfItems.Count > 0)
        {
            BoostItems();
        }
    }
}
