
using System.Collections;
using UnityEngine;

public class CustomerSpawner : MonoBehaviour
{
    public GameObject customerPrefab;
    public Transform spawnPoint;
    public float timeBetweenCustomers = 3f;

    public CustomerOrder CurrentCustomer { get; private set; }

    private void Start()
    {
        SpawnCustomer();
    }

    private void SpawnCustomer()
    {
        if (customerPrefab == null || spawnPoint == null)
        {
            Debug.LogWarning("CustomerSpawner not configured!");
            return;
        }

        GameObject newCustomer = Instantiate(
            customerPrefab,
            spawnPoint.position,
            Quaternion.identity
        );

        CurrentCustomer =
            newCustomer.GetComponent<CustomerOrder>();

        if (CurrentCustomer == null)
        {
            Debug.LogError(
                "Customer prefab needs CustomerOrder!"
            );

            Destroy(newCustomer);
            return;
        }

        CurrentCustomer.Initialize(this);
    }

    public void CustomerCompleted(CustomerOrder customer)
    {
        if (customer != CurrentCustomer)
            return;

        CurrentCustomer = null;

        Destroy(customer.gameObject);

        StartCoroutine(WaitForNextCustomer());
    }

    private IEnumerator WaitForNextCustomer()
    {
        yield return new WaitForSeconds(timeBetweenCustomers);

        SpawnCustomer();
    }
}
