
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CustomerSpawner : MonoBehaviour
{
    [Header("Customer Prefabs")]
    public GameObject[] customerPrefabs;

    [Header("Waiting Positions")]
    public Transform[] customerSlots;

    // If assigned, the slots are spread evenly along
    // the width of this counter at the start of the game,
    // so customers always stand in front of it.
    // Each slot keeps its own Y position.
    public SpriteRenderer counter;

    [Header("Spawn Settings")]
    public int maxCustomers = 3;
    public float spawnInterval = 10f;

    [Header("Patience")]
    public float minPatience = 40f;
    public float maxPatience = 90f;

    [Header("Order Settings")]
    public int minProducts = 1;
    public int maxProducts = 3;
    // Chance that an item repeats one already in the order.
    [Range(0f, 1f)]
    public float duplicateChance = 0.3f;

    [Header("Game Manager")]
    public GameManager gameManager;
    public CleaningStation cleaningStation;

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
        AlignSlotsToCounter();
        StartCoroutine(SpawnLoop());
    }

    // Divide the counter into equal parts and put
    // one slot in the middle of each part.
    private void AlignSlotsToCounter()
    {
        if (counter == null ||
            customerSlots == null ||
            customerSlots.Length == 0)
            return;

        Bounds bounds = counter.bounds;
        int count = customerSlots.Length;

        for (int i = 0; i < count; i++)
        {
            Transform slot = customerSlots[i];

            if (slot == null)
                continue;

            float t = (i + 0.5f) / count;

            Vector3 position = slot.position;
            position.x = Mathf.Lerp(
                bounds.min.x,
                bounds.max.x,
                t
            );

            slot.position = position;
        }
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

        FoodType[] products = PickProducts();

        FoodType first = products[0];
        FoodType second = products[1];
        FoodType third = products[2];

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

    // Picks three products. Each product after the first has a
    // duplicateChance of repeating an item already in the order;
    // otherwise it is an item that isn't in the order yet.
    private FoodType[] PickProducts()
    {
        List<FoodType> unused = new List<FoodType>
        {
            FoodType.Burger,
            FoodType.Fries,
            FoodType.Milkshake
        };

        List<FoodType> picked = new List<FoodType>();

        for (int i = 0; i < 3; i++)
        {
            bool repeat = picked.Count > 0 &&
                          (unused.Count == 0 || Random.value < duplicateChance);

            if (repeat)
            {
                picked.Add(picked[Random.Range(0, picked.Count)]);
            }
            else
            {
                int index = Random.Range(0, unused.Count);
                picked.Add(unused[index]);
                unused.RemoveAt(index);
            }
        }

        return picked.ToArray();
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
            if (cleaningStation != null)
                cleaningStation.AddDirtyPlate();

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
