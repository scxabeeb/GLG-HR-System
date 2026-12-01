(() => {
  const audience = document.getElementById('message-audience');
  if (!audience) return;
  const people = document.getElementById('message-people');
  const department = document.getElementById('message-department');
  const rows = [...document.querySelectorAll('.message-person')];
  function update() {
    const individual = audience.value === 'individual';
    people.hidden = !['individual', 'group'].includes(audience.value);
    department.hidden = audience.value !== 'department';
    document.getElementById('message-all').hidden = audience.value !== 'all';
    rows.forEach(row => { row.querySelector('input').disabled = people.hidden; });
    department.querySelector('select').disabled = department.hidden;
    const selected = rows.filter(row => row.querySelector('input').checked).length;
    document.getElementById('message-selection').textContent = `${selected} selected. ${individual ? 'Choose exactly one employee.' : 'Each employee receives one message.'}`;
  }
  audience.addEventListener('change', update);
  people.addEventListener('change', event => {
    if (audience.value === 'individual' && event.target.checked) rows.forEach(row => { const checkbox = row.querySelector('input'); if (checkbox !== event.target) checkbox.checked = false; });
    update();
  });
  document.getElementById('message-search').addEventListener('input', event => {
    const query = event.target.value.toLocaleLowerCase().trim();
    rows.forEach(row => { row.hidden = !row.dataset.search.includes(query); });
  });
  update();
})();
