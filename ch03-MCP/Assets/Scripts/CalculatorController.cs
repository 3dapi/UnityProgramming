using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

public class CalculatorController : MonoBehaviour
{
    [SerializeField] private Text display;
    [SerializeField] private Text expressionDisplay;

    private const int MaxInputDigits = 12;

    private enum InputState
    {
        Editing,
        WaitingForOperand,
        Result,
        Transformed,
        Error
    }

    private InputState state;
    private string entry = "0";
    private string expression = "";
    private decimal currentValue;
    private decimal accumulator;
    private string pendingOperator;
    private string repeatOperator;
    private decimal repeatOperand;

    private void Awake()
    {
        Clear();
    }

    public void PressKey(string key)
    {
        if (key == "AC" || key == "C")
        {
            Clear();
            return;
        }

        bool isDigit = key != null && key.Length == 1 && key[0] >= '0' && key[0] <= '9';
        if (state == InputState.Error)
        {
            if (!isDigit && key != ".")
                return;

            Clear();
        }

        try
        {
            if (isDigit || key == ".")
            {
                EnterDigit(key);
            }
            else
            {
                switch (key)
                {
                    case "+/−":
                    case "+/-":
                    case "±":
                        ToggleSign();
                        break;
                    case "%":
                        ApplyPercent();
                        break;
                    case "=":
                        Evaluate();
                        break;
                    case "+":
                    case "−":
                    case "×":
                    case "÷":
                        SelectOperator(key);
                        break;
                    case "-":
                        SelectOperator("−");
                        break;
                    case "*":
                        SelectOperator("×");
                        break;
                    case "/":
                        SelectOperator("÷");
                        break;
                }
            }
        }
        catch (DivideByZeroException)
        {
            ShowError("Cannot divide by zero");
        }
        catch (OverflowException)
        {
            ShowError("Result exceeds range");
        }

        UpdateDisplay();
    }

    private void Clear()
    {
        state = InputState.Editing;
        entry = "0";
        expression = "";
        currentValue = 0;
        accumulator = 0;
        pendingOperator = null;
        repeatOperator = null;
        repeatOperand = 0;
        UpdateDisplay();
    }

    private void EnterDigit(string key)
    {
        if (state != InputState.Editing)
        {
            if (pendingOperator == null)
            {
                expression = "";
                repeatOperator = null;
            }

            entry = "0";
            state = InputState.Editing;
        }

        if (key == ".")
        {
            if (!entry.Contains("."))
                entry += ".";
        }
        else if (entry == "0" || entry == "-0")
        {
            entry = entry.StartsWith("-", StringComparison.Ordinal) ? "-" + key : key;
        }
        else if (entry.Replace("-", "").Replace(".", "").Length < MaxInputDigits)
        {
            entry += key;
        }

        currentValue = decimal.Parse(entry, CultureInfo.InvariantCulture);
    }

    private void ToggleSign()
    {
        if (state == InputState.WaitingForOperand)
        {
            currentValue = 0;
            entry = "-0";
            state = InputState.Editing;
        }
        else if (state == InputState.Editing)
        {
            entry = entry.StartsWith("-", StringComparison.Ordinal) ? entry.Substring(1) : "-" + entry;
            currentValue = -currentValue;
        }
        else
        {
            currentValue = -currentValue;
            entry = Format(currentValue);
            state = InputState.Transformed;
            if (pendingOperator == null)
            {
                expression = "";
                repeatOperator = null;
            }
        }
    }

    private void ApplyPercent()
    {
        currentValue /= 100m;
        if (pendingOperator == "+" || pendingOperator == "−")
            currentValue *= accumulator;

        entry = Format(currentValue);
        state = InputState.Transformed;
        if (pendingOperator == null)
        {
            expression = "";
            repeatOperator = null;
        }
    }

    private void SelectOperator(string operation)
    {
        if (pendingOperator != null && state != InputState.WaitingForOperand)
            currentValue = Calculate(accumulator, currentValue, pendingOperator);

        accumulator = currentValue;
        pendingOperator = operation;
        repeatOperator = null;
        entry = Format(currentValue);
        expression = Format(accumulator) + " " + operation;
        state = InputState.WaitingForOperand;
    }

    private void Evaluate()
    {
        if (pendingOperator != null)
        {
            repeatOperand = state == InputState.WaitingForOperand ? accumulator : currentValue;
            repeatOperator = pendingOperator;
            currentValue = Calculate(accumulator, repeatOperand, pendingOperator);
            expression = Format(accumulator) + " " + pendingOperator + " " + Format(repeatOperand) + " =";
            pendingOperator = null;
        }
        else if (repeatOperator != null && state == InputState.Result)
        {
            expression = Format(currentValue) + " " + repeatOperator + " " + Format(repeatOperand) + " =";
            currentValue = Calculate(currentValue, repeatOperand, repeatOperator);
        }

        entry = Format(currentValue);
        state = InputState.Result;
    }

    private static decimal Calculate(decimal left, decimal right, string operation)
    {
        switch (operation)
        {
            case "+": return left + right;
            case "−": return left - right;
            case "×": return left * right;
            case "÷": return left / right;
            default: return right;
        }
    }

    private static string Format(decimal value)
    {
        return value.ToString("G12", CultureInfo.InvariantCulture);
    }

    private void ShowError(string message)
    {
        state = InputState.Error;
        entry = "Error";
        expression = message;
        pendingOperator = null;
        repeatOperator = null;
    }

    private void UpdateDisplay()
    {
        if (display != null)
            display.text = entry;

        if (expressionDisplay != null)
            expressionDisplay.text = expression;
    }
}
