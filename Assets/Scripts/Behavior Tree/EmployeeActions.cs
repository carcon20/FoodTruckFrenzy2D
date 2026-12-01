using Pada1.BBCore;          // [Action], [Help]
using Pada1.BBCore.Tasks;    // TaskStatus
using BBUnity.Actions;       // GOAction

// Shared base: every employee action finds
// the EmployeeContext on the same GameObject.
public abstract class EmployeeAction : GOAction
{
    protected EmployeeContext ctx;

    public override void OnStart()
    {
        ctx = gameObject.GetComponent<EmployeeContext>();
    }
}

// ================= Preparing =================

[Action("FoodTruck/PickCookTask")]
[Help("Utility AI: picks the most urgent item to cook. Fails if there is nothing to cook.")]
public class PickCookTaskAction : EmployeeAction
{
    public override TaskStatus OnUpdate()
    {
        if (ctx == null || !ctx.PickCookTask())
            return TaskStatus.FAILED;

        return TaskStatus.COMPLETED;
    }
}

[Action("FoodTruck/WalkToStation")]
[Help("Walks to the station for the picked item. Fails if the item is no longer needed.")]
public class WalkToStationAction : EmployeeAction
{
    public override TaskStatus OnUpdate()
    {
        if (ctx == null || !ctx.IsCookTaskValid())
            return TaskStatus.FAILED;

        bool arrived = ctx.StepTowards(ctx.StationPosition);

        return arrived ? TaskStatus.COMPLETED : TaskStatus.RUNNING;
    }
}

[Action("FoodTruck/WaitForStationFree")]
[Help("Waits until the station is free. Fails if the item is no longer needed.")]
public class WaitForStationFreeAction : EmployeeAction
{
    public override TaskStatus OnUpdate()
    {
        if (ctx == null || !ctx.IsCookTaskValid())
            return TaskStatus.FAILED;

        if (ctx.IsStationBusy(ctx.TargetFood))
            return TaskStatus.RUNNING;

        return TaskStatus.COMPLETED;
    }
}

[Action("FoodTruck/StartCooking")]
[Help("Starts preparing the picked item at its station.")]
public class StartCookingAction : EmployeeAction
{
    public override TaskStatus OnUpdate()
    {
        if (ctx == null || !ctx.IsCookTaskValid())
            return TaskStatus.FAILED;

        bool started = ctx.TryPrepare(ctx.TargetFood);

        return started ? TaskStatus.COMPLETED : TaskStatus.FAILED;
    }
}

[Action("FoodTruck/WaitForFood")]
[Help("Waits at the station until the food is in the employee's hands.")]
public class WaitForFoodAction : EmployeeAction
{
    public override TaskStatus OnUpdate()
    {
        if (ctx == null)
            return TaskStatus.FAILED;

        if (ctx.Carrier.HasFood)
            return TaskStatus.COMPLETED;

        // Station finished but we got nothing: give up.
        if (!ctx.IsStationBusy(ctx.TargetFood))
            return TaskStatus.FAILED;

        return TaskStatus.RUNNING;
    }
}

// ============ Serving: Deliver ============

[Action("FoodTruck/FindCustomerForFood")]
[Help("Utility AI: picks the most urgent customer who needs the carried item. Fails if nobody does.")]
public class FindCustomerForFoodAction : EmployeeAction
{
    public override TaskStatus OnUpdate()
    {
        if (ctx == null || !ctx.FindCustomerForFood())
            return TaskStatus.FAILED;

        return TaskStatus.COMPLETED;
    }
}

[Action("FoodTruck/WalkToCustomer")]
[Help("Walks to the picked customer. Switches to another customer if needed. Fails if nobody needs the item.")]
public class WalkToCustomerAction : EmployeeAction
{
    public override TaskStatus OnUpdate()
    {
        if (ctx == null || !ctx.KeepDeliveryTarget())
            return TaskStatus.FAILED;

        bool arrived = ctx.StepTowards(
            ctx.TargetCustomer.interactionPoint.position
        );

        return arrived ? TaskStatus.COMPLETED : TaskStatus.RUNNING;
    }
}

[Action("FoodTruck/DeliverFood")]
[Help("Gives the carried item to the picked customer.")]
public class DeliverFoodAction : EmployeeAction
{
    public override TaskStatus OnUpdate()
    {
        if (ctx == null || !ctx.KeepDeliveryTarget())
            return TaskStatus.FAILED;

        // If the target changed at the last moment,
        // walk to the new customer first.
        if (!ctx.StepTowards(ctx.TargetCustomer.interactionPoint.position))
            return TaskStatus.RUNNING;

        bool delivered = ctx.TargetCustomer.TryDeliver(ctx.Carrier);

        return delivered ? TaskStatus.COMPLETED : TaskStatus.FAILED;
    }
}

// ============ Serving: Throw away ============

[Action("FoodTruck/WalkToTrash")]
[Help("Walks to the trash station with the carried item.")]
public class WalkToTrashAction : EmployeeAction
{
    public override TaskStatus OnUpdate()
    {
        if (ctx == null ||
            !ctx.Carrier.HasFood ||
            ctx.trashStation == null ||
            ctx.trashStation.interactionPoint == null)
            return TaskStatus.FAILED;

        bool arrived = ctx.StepTowards(
            ctx.trashStation.interactionPoint.position
        );

        return arrived ? TaskStatus.COMPLETED : TaskStatus.RUNNING;
    }
}

[Action("FoodTruck/DiscardFood")]
[Help("Throws the carried item away.")]
public class DiscardFoodAction : EmployeeAction
{
    public override TaskStatus OnUpdate()
    {
        if (ctx == null || ctx.trashStation == null)
            return TaskStatus.FAILED;

        bool discarded = ctx.trashStation.TryDiscard(ctx.Carrier);

        return discarded ? TaskStatus.COMPLETED : TaskStatus.FAILED;
    }
}

// ================= Cleaning =================

[Action("FoodTruck/NeedsCleaning")]
[Help("Succeeds when there are dirty plates. Fails otherwise.")]
public class NeedsCleaningAction : EmployeeAction
{
    public override TaskStatus OnUpdate()
    {
        if (ctx == null || !ctx.NeedsCleaning())
            return TaskStatus.FAILED;

        return TaskStatus.COMPLETED;
    }
}

[Action("FoodTruck/WalkToCleaningStation")]
[Help("Walks to the cleaning station. Fails if there is nothing left to clean.")]
public class WalkToCleaningStationAction : EmployeeAction
{
    public override TaskStatus OnUpdate()
    {
        if (ctx == null || !ctx.NeedsCleaning())
            return TaskStatus.FAILED;

        bool arrived = ctx.StepTowards(ctx.CleaningPosition);

        return arrived ? TaskStatus.COMPLETED : TaskStatus.RUNNING;
    }
}

[Action("FoodTruck/StartCleaning")]
[Help("Starts cleaning one plate. Fails if the station is busy or empty.")]
public class StartCleaningAction : EmployeeAction
{
    public override TaskStatus OnUpdate()
    {
        if (ctx == null || ctx.cleaningStation == null)
            return TaskStatus.FAILED;

        bool started = ctx.cleaningStation.TryStartCleaning(ctx.Carrier);

        return started ? TaskStatus.COMPLETED : TaskStatus.FAILED;
    }
}

[Action("FoodTruck/WaitForCleaning")]
[Help("Waits until the plate is clean.")]
public class WaitForCleaningAction : EmployeeAction
{
    public override TaskStatus OnUpdate()
    {
        if (ctx == null || ctx.cleaningStation == null)
            return TaskStatus.FAILED;

        return ctx.cleaningStation.IsBusy
            ? TaskStatus.RUNNING
            : TaskStatus.COMPLETED;
    }
}
