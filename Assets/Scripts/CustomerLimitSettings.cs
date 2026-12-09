using UnityEngine;

[RequireComponent(typeof(CustomerSpawner))]
public class CustomerLimitSettings : MonoBehaviour
{
    private void Awake()
    {
        CustomerSpawner spawner = GetComponent<CustomerSpawner>();

        spawner.maxCustomers = Mathf.Clamp(
            MainMenuController.SelectedCustomerCount,
            1,
            3
        );
    }
}