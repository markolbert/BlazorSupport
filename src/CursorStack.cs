namespace J4JSoftware.BlazorSupport;

using System;
using System.Collections.Generic;

// thanx to Gemini!
public class CursorStack<T>
{
    private readonly List<T> _items = [];
    private int _currentIndex = -1;

    public int Count => _items.Count;
    public int CurrentIndex => _currentIndex;
    public T Root => _items.Count > 0
        ? _items[0]
        : throw new InvalidOperationException("Stack is empty.");

    public T Current => _currentIndex >= 0
        ? _items[_currentIndex]
        : throw new InvalidOperationException("Stack is empty or cursor is before the start.");

    public bool CanGoBack => _currentIndex > 0;
    public bool CanGoForward => _currentIndex < _items.Count - 1;

    // Adds a new item at the current position.
    // Note: Like a browser history, this discards any "forward" items.
    public void Push(T item)
    {
        // If we stepped back, remove everything "above" the current index
        if (_currentIndex < _items.Count - 1)
        {
            _items.RemoveRange(_currentIndex + 1, _items.Count - (_currentIndex + 1));
        }

        _items.Add(item);
        _currentIndex++;
    }

    // Moves the cursor down a level (like Pop, but keeps the item)
    public T Back()
    {
        if (!CanGoBack)
            throw new InvalidOperationException("Cannot move back further.");

        _currentIndex--;
        return _items[_currentIndex];
    }

    // Moves the cursor up a level (like Redo / Forward)
    public T Forward()
    {
        if (!CanGoForward)
            throw new InvalidOperationException("Cannot move forward further.");

        _currentIndex++;
        return _items[_currentIndex];
    }
}