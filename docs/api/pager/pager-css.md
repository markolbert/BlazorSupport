# CSS Classes Required by J4JPager

A number of CSS classes need to be defined so `J4JPager` can
function properly. These are defined in an *isolated CSS file* associated
with `J4JPager` (**J4JPager.razor.css** in the source code):

```css
div.pagination {
    display: flex;
    gap: 20px;
    margin-top: 10px;
}

span.paging {
    color: #4CAF50;
    cursor: pointer;
}

span.non-paging {
    color: lightgray;
}
```

[*return to J4JPager*](pager.md)
