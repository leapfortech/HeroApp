using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

using Leap.UI.Elements;

using Sirenix.OdinInspector;

public class MultilineEditionAction : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField]
    private InputField inputField;

    [SerializeField]
    private float holdDelay = 1f;

    Coroutine coPaste;
    private int selectionPos = -1;
    private bool done = false;

    public void OnPointerDown(PointerEventData eventData)
    {
        selectionPos = inputField.SelectionStringEndPosition;
        coPaste = StartCoroutine(Paste());
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!done)
            StopCoroutine(coPaste);
        selectionPos = -1;
        done = false;

        ShowMenu();
    }

    private IEnumerator Paste()
    {
        yield return new WaitForSeconds(holdDelay);

        done = true;

        if (inputField.SelectionStringEndPosition != selectionPos)
            yield break;

        ShowMenu();
    }

    private void ShowMenu()
    {
        Debug.Log("Show menu");
    }

    private void DoPaste()
    {
        if (inputField.SelectionStringBeginPosition < inputField.SelectionStringEndPosition)
        {
            inputField.Text = inputField.Text.Remove(inputField.SelectionStringBeginPosition, inputField.SelectionStringEndPosition - inputField.SelectionStringBeginPosition);
            inputField.CaretPosition = inputField.SelectionStringBeginPosition;
        }
        else if (inputField.SelectionStringBeginPosition < inputField.SelectionStringEndPosition)
        {
            inputField.Text = inputField.Text.Remove(inputField.SelectionStringEndPosition, inputField.SelectionStringBeginPosition - inputField.SelectionStringEndPosition);
            inputField.CaretPosition = inputField.SelectionStringEndPosition;
        }

        inputField.Text = inputField.Text.Insert(inputField.CaretPosition, GUIUtility.systemCopyBuffer);
        inputField.CaretPosition += GUIUtility.systemCopyBuffer.Length;
    }
}