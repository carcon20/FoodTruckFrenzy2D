# Food Truck Frenzy
### A 2D cooking game developed in Unity

In this project we create a cooking game in Unity, where the player works together with an AI employee to run a food truck.  

Customers arrive, order food, and wait to be served. The player and the employee must prepare meals and deliver them before the customers lose patience. The goal is to complete as many orders as possible during a shift.  
The game takes place in a small food truck kitchen with ingredient stations, a cooking station, a serving counter, and a cleaning area. 

Our focus is the employee’s ability to choose useful tasks and work alongside the player. For example, it should serve a finished meal if a customer is about to leave, instead of starting a new order.  

For that purposes we use Finite State Machines (FSM) for the customers, Utility AI for the employee’s priorities, and a Behaviour Tree (BT) to carry out its tasks. 
