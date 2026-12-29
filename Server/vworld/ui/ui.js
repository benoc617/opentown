// Extras only: every form works without this.
document.addEventListener("submit", (event) => {
  const question = event.target.dataset.confirm;
  if (question && !window.confirm(question)) event.preventDefault();
});
document.addEventListener("click", (event) => {
  const id = event.target.dataset.copy;
  if (!id) return;
  const field = document.getElementById(id);
  field.select();
  navigator.clipboard?.writeText(field.value).then(() => { event.target.textContent = "Copied"; });
});
