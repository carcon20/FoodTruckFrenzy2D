
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CustomerSpawner : MonoBehaviour
{
    [Header("Customer Prefabs")]
    public GameObject[] customerPrefabs;

    [Header("Waiting Positions")]
    public Transform[] customerSlots;

    [Header("Spawn Settings")]
    public int maxCustomers = 3;
    public float spawnInterval = 10f;

    [Header("Patience")]
    public float minPatience = 40f;
    public float maxPatience = 90f;

    [Header("Order Settings")]
    public int minProducts = 1;
    public int maxProducts = 3;

    [Header("Game Manager")]
    public GameManager gameManager;

    private readonly List<CustomerOrder> customers =
        new List<CustomerOrder>();

    private readonly Dictionary<CustomerOrder, int> occupiedSlots =
        new Dictionary<CustomerOrder, int>();

    public IReadOnlyList<CustomerOrder> ActiveCustomers
        => customers;

    public CustomerOrder CurrentCustomer
        => customers.Count > 0 ? customers[0] : null;

    public int CompletedOrders { get; private set; }
    public int LostCustomers { get; private set; }

    private void Start()
    {
        StartCoroutine(SpawnLoop());
    }

    private IEnumerator SpawnLoop()
    {
        while (true)
        {
            TrySpawnCustomer();

            yield return new WaitForSeconds(
                Mathf.Max(0.1f, spawnInterval)
            );
        }
    }

    private void TrySpawnCustomer()
    {
        if (customerPrefabs == null ||
            customerPrefabs.Length == 0 ||
            customerSlots == null ||
            customerSlots.Length == 0)
            return;

        if (customers.Count >= maxCustomers)
            return;

        int slotIndex = FindFreeSlot();

        if (slotIndex == -1)
            return;

        Transform slot = customerSlots[slotIndex];

        GameObject prefab = customerPrefabs[
            Random.Range(0, customerPrefabs.Length)
        ];

        if (prefab == null)
            return;

        GameObject obj = Instantiate(
            prefab,
            slot.position,
            Quaternion.identity
        );

        CustomerOrder customer =
            obj.GetComponent<CustomerOrder>();

        if (customer == null)
        {
            Debug.LogError(
                "Customer prefab needs CustomerOrder!"
            );

            Destroy(obj);
            return;
        }

        // Random number of products: 1, 2 or 3
        int minCount = Mathf.Clamp(minProducts, 1, 3);
        int maxCount = Mathf.Clamp(maxProducts, minCount, 3);

        int count = Random.Range(
            minCount,
            maxCount + 1
        );

        // Three different products, no duplicates
        List<FoodType> availableFoods = new List<FoodType>
        {
            FoodType.Burger,
            FoodType.Fries,
            FoodType.Milkshake
        };

        // Shuffle products
        for (int i = availableFoods.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);

            FoodType temp = availableFoods[i];
            availableFoods[i] = availableFoods[randomIndex];
            availableFoods[randomIndex] = temp;
        }

        FoodType first = availableFoods[0];
        FoodType second = availableFoods[1];
        FoodType third = availableFoods[2];

        // Random patience
        float patience = Random.Range(
            Mathf.Max(1f, minPatience),
            Mathf.Max(1f, minPatience, maxPatience)
        );

        customers.Add(customer);
        occupiedSlots[customer] = slotIndex;

        customer.Initialize(
            this,
            first,
            second,
            third,
            count,
            patience
        );

        Debug.Log(
            "Customer spawned with " +
            count + " products and " +
            Mathf.CeilToInt(patience) +
            "s patience"
        );
    }

    private int FindFreeSlot()
    {
        for (int i = 0; i < customerSlots.Length; i++)
        {
            if (customerSlots[i] == null)
                continue;

            if (!occupiedSlots.ContainsValue(i))
                return i;
        }

        return -1;
    }

    public void CustomerFinished(
        CustomerOrder customer,
        bool served)
    {
        if (customer == null ||
            !customers.Contains(customer))
            return;

        if (served)
        {
            CompletedOrders++;

            float waitTime =
                customer.maxPatience -
                customer.RemainingPatience;

            if (gameManager != null)
            {
                gameManager.RegisterCompletedOrder(
                    waitTime,
                    customer.RemainingPatience,
                    customer.maxPatience
                );
            }
        }
        else
        {
            LostCustomers++;

            if (gameManager != null)
                gameManager.RegisterLostCustomer();
        }

        customers.Remove(customer);
        occupiedSlots.Remove(customer);

        Destroy(customer.gameObject);
    }
}
