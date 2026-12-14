using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;

// Scenario tests for the AI employee's decisions.
//
// Every scenario builds its own small kitchen, asks the employee
// to decide, compares the decision with the expected one, and
// cleans up again. Results appear on screen and in the Console.
public class EmployeeScenarioTests : MonoBehaviour
{
    private class Result
    {
        public string name;
        public string expected;
        public string actual;
        public bool passed;
    }

    private readonly List<Result> results = new List<Result>();

    // Objects of the scenario that is running now.
    private GameObject world;
    private EmployeeContext employee;
    private FoodCarrier player;
    private CustomerSpawner spawner;
    private CleaningStation cleaning;
    private GameObject burgerPrefab, friesPrefab, milkshakePrefab;

    private IEnumerator Start()
    {
        yield return Run("1. Patience: urgent customer first",
            "Cook for A (10s left)", Scenario1_Patience);
        yield return Run("2. Prep time: faster item first",
            "Cook Milkshake (1s)", Scenario2_PrepTime);
        yield return Run("3. Distance: closer station breaks a tie",
            "Cook Burger (closer)", Scenario3_Distance);
        yield return Run("4. Player holds the burger",
            "Cook Fries, not Burger", Scenario4_PlayerHoldsItem);
        yield return Run("5a. Dirty plates, customers waiting",
            "Don't clean", Scenario5a_NoCleaningWhenBusy);
        yield return Run("5b. Dirty plates, no customers",
            "Clean", Scenario5b_CleanInSpareTime);
        yield return Run("6. Cleaning station full",
            "Clean, don't cook", Scenario6_StationFull);
        yield return Run("7. Player takes the target customer",
            "Switch to customer B", Scenario7_Retarget);
        yield return Run("8. Nobody needs the held item",
            "No customer (throw away)", Scenario8_NobodyNeedsIt);

        int passed = results.FindAll(r => r.passed).Count;
        Debug.Log("=== Scenario tests: " + passed + "/" +
                  results.Count + " passed ===");
    }

    // Builds a fresh kitchen, runs one scenario, cleans up.
    private IEnumerator Run(string name, string expected,
        System.Func<string> scenario)
    {
        BuildKitchen();
        yield return null; // let Awake/Start run

        string actual;
        try { actual = scenario(); }
        catch (System.Exception e) { actual = "ERROR: " + e.Message; }

        bool passed = actual == expected;
        results.Add(new Result
        {
            name = name, expected = expected,
            actual = actual, passed = passed
        });

        Debug.Log((passed ? "PASS  " : "FAIL  ") + name +
                  " | expected: " + expected + " | actual: " + actual);

        Destroy(world);
        Destroy(burgerPrefab);
        Destroy(friesPrefab);
        Destroy(milkshakePrefab);
        yield return null; // let Destroy finish
    }

    // ===================== Scenarios =====================

    private string Scenario1_Patience()
    {
        SetPrepTimes(2f, 2f, 2f);
        CustomerOrder a = AddCustomer("A", 10f, FoodType.Burger);
        AddCustomer("B", 80f, FoodType.Fries);

        if (!employee.PickCookTask()) return "Nothing to cook";
        return employee.TargetCustomer == a ? "Cook for A (10s left)"
                                            : "Cook for B (80s left)";
    }

    private string Scenario2_PrepTime()
    {
        SetPrepTimes(5f, 2f, 1f);
        AddCustomer("A", 50f, FoodType.Burger);
        AddCustomer("B", 50f, FoodType.Milkshake);

        if (!employee.PickCookTask()) return "Nothing to cook";
        return "Cook " + employee.TargetFood + PrepLabel(employee.TargetFood);
    }

    private string Scenario3_Distance()
    {
        SetPrepTimes(2f, 2f, 2f);
        // Burger station close by, fries station far away.
        PlaceStation(FoodType.Burger, new Vector3(2f, 0f, 0f));
        PlaceStation(FoodType.Fries, new Vector3(10f, 0f, 0f));

        AddCustomer("A", 50f, FoodType.Burger);
        AddCustomer("B", 50f, FoodType.Fries);

        if (!employee.PickCookTask()) return "Nothing to cook";
        return employee.TargetFood == FoodType.Burger
            ? "Cook Burger (closer)" : "Cook " + employee.TargetFood + " (further)";
    }

    private string Scenario4_PlayerHoldsItem()
    {
        SetPrepTimes(2f, 2f, 2f);
        AddCustomer("A", 30f, FoodType.Burger, FoodType.Fries);
        player.TryReceiveFood(burgerPrefab);

        if (!employee.PickCookTask()) return "Nothing to cook";
        return employee.TargetFood == FoodType.Burger
            ? "Cook Burger (double work)" : "Cook " + employee.TargetFood + ", not Burger";
    }

    private string Scenario5a_NoCleaningWhenBusy()
    {
        AddCustomer("A", 50f, FoodType.Burger);
        cleaning.AddDirtyPlate();
        cleaning.AddDirtyPlate();

        return employee.NeedsCleaning() ? "Clean" : "Don't clean";
    }

    private string Scenario5b_CleanInSpareTime()
    {
        cleaning.AddDirtyPlate();
        cleaning.AddDirtyPlate();

        return employee.NeedsCleaning() ? "Clean" : "Don't clean";
    }

    private string Scenario6_StationFull()
    {
        AddCustomer("A", 50f, FoodType.Burger);
        for (int i = 0; i < cleaning.maxPlates; i++)
            cleaning.AddDirtyPlate();

        bool cleans = employee.NeedsCleaning();
        bool cooks = employee.PickCookTask();

        if (cleans && !cooks) return "Clean, don't cook";
        return (cleans ? "Clean" : "Don't clean") + ", " +
               (cooks ? "cook" : "don't cook");
    }

    private string Scenario7_Retarget()
    {
        CustomerOrder a = AddCustomer("A", 10f, FoodType.Burger);
        CustomerOrder b = AddCustomer("B", 60f, FoodType.Burger);
        employee.Carrier.TryReceiveFood(burgerPrefab);

        // Employee picks the most urgent customer: A.
        if (!employee.FindCustomerForFood()) return "No customer found";
        if (employee.TargetCustomer != a) return "Picked B first";

        // Now the player also picks up a burger: it is reserved for A.
        player.TryReceiveFood(burgerPrefab);

        if (!employee.KeepDeliveryTarget()) return "Gave up (throws it away)";
        return employee.TargetCustomer == b ? "Switch to customer B"
                                            : "Stayed with customer A";
    }

    private string Scenario8_NobodyNeedsIt()
    {
        AddCustomer("A", 50f, FoodType.Burger);
        AddCustomer("B", 50f, FoodType.Fries);
        employee.Carrier.TryReceiveFood(milkshakePrefab);

        return employee.FindCustomerForFood()
            ? "Deliver to " + employee.TargetCustomer.name
            : "No customer (throw away)";
    }

    // ===================== Kitchen setup =====================

    private void BuildKitchen()
    {
        world = new GameObject("TestKitchen");

        burgerPrefab = MakeFood(FoodType.Burger);
        friesPrefab = MakeFood(FoodType.Fries);
        milkshakePrefab = MakeFood(FoodType.Milkshake);

        // Spawner: only used as the list of active customers.
        // No prefabs, so it never spawns customers itself.
        spawner = Child("Spawner", Vector3.zero).AddComponent<CustomerSpawner>();
        spawner.maxPatience = 90f;

        cleaning = Child("CleaningStation", new Vector3(-6f, 0f, 0f))
            .AddComponent<CleaningStation>();
        cleaning.interactionPoint = cleaning.transform;
        cleaning.maxPlates = 5;

        BurgerStation burger = Child("Burger", new Vector3(5f, 0f, 0f))
            .AddComponent<BurgerStation>();
        burger.interactionPoint = burger.transform;
        burger.burgerPrefab = burgerPrefab;

        FriesStation fries = Child("Fries", new Vector3(5f, 0f, 0f))
            .AddComponent<FriesStation>();
        fries.interactionPoint = fries.transform;
        fries.friesPrefab = friesPrefab;

        MilkshakeStation shake = Child("Milkshake", new Vector3(5f, 0f, 0f))
            .AddComponent<MilkshakeStation>();
        shake.interactionPoint = shake.transform;
        shake.milkshakePrefab = milkshakePrefab;

        TrashStation trash = Child("Trash", new Vector3(-6f, 3f, 0f))
            .AddComponent<TrashStation>();
        trash.interactionPoint = trash.transform;

        player = MakeCarrier("Player", new Vector3(0f, -3f, 0f));

        // EmployeeContext adds its own FoodCarrier (RequireComponent).
        GameObject emp = Child("Employee", Vector3.zero);
        employee = emp.AddComponent<EmployeeContext>();
        employee.Carrier.holdPoint = HoldPoint(emp);

        employee.customerSpawner = spawner;
        employee.burgerStation = burger;
        employee.friesStation = fries;
        employee.milkshakeStation = shake;
        employee.trashStation = trash;
        employee.cleaningStation = cleaning;
        employee.playerFoodCarrier = player;
    }

    private CustomerOrder AddCustomer(string name, float patience,
        params FoodType[] products)
    {
        // Customers stand in a row at y = 3.
        int index = spawner.ActiveCustomers.Count;
        GameObject obj = Child(name, new Vector3(index * 2f, 3f, 0f));

        CustomerOrder customer = obj.AddComponent<CustomerOrder>();
        customer.interactionPoint = obj.transform;

        FoodType first = products[0];
        FoodType second = products.Length > 1 ? products[1] : first;
        FoodType third = products.Length > 2 ? products[2] : first;

        // Owner null: the test controls the list itself.
        customer.Initialize(null, first, second, third,
            products.Length, patience);

        // ActiveCustomers is read-only, so add to the private list.
        FieldInfo field = typeof(CustomerSpawner).GetField(
            "customers", BindingFlags.NonPublic | BindingFlags.Instance);
        ((List<CustomerOrder>)field.GetValue(spawner)).Add(customer);

        return customer;
    }

    private void SetPrepTimes(float burger, float fries, float milkshake)
    {
        employee.burgerStation.preparationTime = burger;
        employee.friesStation.preparationTime = fries;
        employee.milkshakeStation.preparationTime = milkshake;
    }

    private void PlaceStation(FoodType type, Vector3 position)
    {
        switch (type)
        {
            case FoodType.Burger: employee.burgerStation.transform.position = position; break;
            case FoodType.Fries: employee.friesStation.transform.position = position; break;
            case FoodType.Milkshake: employee.milkshakeStation.transform.position = position; break;
        }
    }

    private string PrepLabel(FoodType type)
    {
        float t = type == FoodType.Burger ? employee.burgerStation.preparationTime
                : type == FoodType.Fries ? employee.friesStation.preparationTime
                : employee.milkshakeStation.preparationTime;
        return " (" + t + "s)";
    }

    private GameObject Child(string name, Vector3 position)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(world.transform);
        obj.transform.position = position;
        return obj;
    }

    private Transform HoldPoint(GameObject owner)
    {
        GameObject hold = new GameObject("HoldPoint");
        hold.transform.SetParent(owner.transform, false);
        return hold.transform;
    }

    private FoodCarrier MakeCarrier(string name, Vector3 position)
    {
        GameObject obj = Child(name, position);
        FoodCarrier carrier = obj.AddComponent<FoodCarrier>();
        carrier.holdPoint = HoldPoint(obj);
        return carrier;
    }

    // A tiny inactive "prefab" with only a FoodItem.
    private GameObject MakeFood(FoodType type)
    {
        GameObject food = new GameObject(type + "Prefab");
        food.SetActive(false);
        food.AddComponent<FoodItem>().foodType = type;
        return food;
    }

    // ===================== Results on screen =====================

    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(20, 20, Screen.width - 40, Screen.height - 40));
        GUILayout.Label("<b>Employee scenario tests</b>", Rich(18));

        foreach (Result r in results)
        {
            string colour = r.passed ? "#3c3" : "#e44";
            GUILayout.Label(
                "<color=" + colour + "><b>" + (r.passed ? "PASS" : "FAIL") +
                "</b></color>  " + r.name +
                "\n        expected: " + r.expected + "   |   actual: " + r.actual,
                Rich(14));
        }

        if (results.Count > 0)
        {
            int passed = results.FindAll(x => x.passed).Count;
            GUILayout.Label("<b>" + passed + " / " + results.Count +
                            " passed</b>", Rich(16));
        }

        GUILayout.EndArea();
    }

    private GUIStyle Rich(int size)
    {
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.richText = true;
        style.fontSize = size;
        return style;
    }
}
