using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponSwitcher : MonoBehaviour
{
    // The starting weapon, counted from 0 in Hierarchy order.
    [SerializeField] int currentWeapon = 0;

    InputAction scrollAction;
    InputAction nextAction;
    InputAction previousAction;
    InputAction[] numberActions;

    void Awake()
    {
        scrollAction = new InputAction("Scroll", InputActionType.Value, "<Mouse>/scroll/y");

        nextAction = new InputAction("NextWeapon", InputActionType.Button);
        nextAction.AddBinding("<Gamepad>/rightShoulder");

        previousAction = new InputAction("PreviousWeapon", InputActionType.Button);
        previousAction.AddBinding("<Gamepad>/leftShoulder");

        // Number keys 1 through 9 select the first nine weapons.
        numberActions = new InputAction[9];
        for (int i = 0; i < numberActions.Length; i++)
        {
            numberActions[i] = new InputAction("Weapon" + (i + 1), InputActionType.Button,
                "<Keyboard>/" + (i + 1));
        }
    }

    void OnEnable()
    {
        scrollAction.Enable();
        nextAction.Enable();
        previousAction.Enable();
        foreach (InputAction a in numberActions) { a.Enable(); }
    }

    void OnDisable()
    {
        scrollAction.Disable();
        nextAction.Disable();
        previousAction.Disable();
        foreach (InputAction a in numberActions) { a.Disable(); }
    }

    void OnDestroy()
    {
        scrollAction.Dispose();
        nextAction.Dispose();
        previousAction.Dispose();
        foreach (InputAction a in numberActions) { a.Dispose(); }
    }

    void Start()
    {
        SetWeaponActive();
    }

    void Update()
    {
        int previousWeapon = currentWeapon;

        ProcessKeyInput();
        ProcessScrollWheel();

        if (previousWeapon != currentWeapon)
        {
            SetWeaponActive();
        }
    }

    private void ProcessKeyInput()
    {
        for (int i = 0; i < numberActions.Length; i++)
        {
            // Ignore number keys that don't have a matching weapon.
            if (numberActions[i].WasPressedThisFrame() && i < transform.childCount)
            {
                currentWeapon = i;
            }
        }
    }

    private void ProcessScrollWheel()
    {
        float scroll = scrollAction.ReadValue<float>();

        // The % (remainder) operator wraps around from the last weapon to the first, and back.
        if (scroll > 0f || nextAction.WasPressedThisFrame())
        {
            currentWeapon = (currentWeapon + 1) % transform.childCount;
        }
        else if (scroll < 0f || previousAction.WasPressedThisFrame())
        {
            currentWeapon = (currentWeapon - 1 + transform.childCount) % transform.childCount;
        }
    }

    // Turns on the current weapon and turns off the others.
    // Every child of this object is treated as a weapon.
    private void SetWeaponActive()
    {
        int weaponIndex = 0;

        foreach (Transform weapon in transform)
        {
            weapon.gameObject.SetActive(weaponIndex == currentWeapon);
            weaponIndex++;
        }
    }
}
