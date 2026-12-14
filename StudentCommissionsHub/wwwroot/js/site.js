// Small helpers for IskoNect pages. Each one only runs on pages that have its elements.

// Browse search: show the budget while you move the slider.
// All the way right means any budget (the server ignores the limit then).
(function () {
    var slider = document.getElementById('search-budget');
    var output = document.getElementById('budget-text');
    if (!slider || !output) return;
    var cap = Number(slider.dataset.budgetCap);
    slider.addEventListener('input', function () {
        var value = Number(slider.value);
        var text = value >= cap ? 'Any budget' : 'Up to \u20B1' + value.toLocaleString('en-US');
        output.textContent = text;
        slider.setAttribute('aria-valuetext', text);
    });
})();

// Messages: filter the conversation list by name as you type.
document.querySelectorAll('[data-filter-list]').forEach(function (input) {
    var list = document.getElementById(input.dataset.filterList);
    var empty = document.getElementById(input.dataset.filterList + '-empty');
    input.addEventListener('input', function () {
        var term = input.value.trim().toLowerCase();
        var shown = 0;
        list.querySelectorAll('[data-filter-text]').forEach(function (item) {
            var match = item.dataset.filterText.toLowerCase().indexOf(term) !== -1;
            item.hidden = !match;
            if (match) shown++;
        });
        if (empty) empty.hidden = shown > 0;
    });
});

// Messages: a quick reply button puts its text in the message box.
document.querySelectorAll('[data-quick-reply]').forEach(function (button) {
    button.addEventListener('click', function () {
        var box = document.getElementById(button.dataset.target);
        box.value = button.dataset.quickReply;
        box.focus();
    });
});
