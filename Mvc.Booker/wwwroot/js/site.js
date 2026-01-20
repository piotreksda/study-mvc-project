const attachSlotPicker = () => {
  document.querySelectorAll("form[data-slot-endpoint]").forEach((form) => {
    const serviceSelect = form.querySelector("select[name='ServiceId']");
    const slotSelect = form.querySelector("select[name='TimeSlotId']");
    const endpoint = form.dataset.slotEndpoint;

    if (!serviceSelect || !slotSelect || !endpoint) {
      return;
    }

    const renderSlots = (slots) => {
      slotSelect.innerHTML = "<option value=''>Select a slot</option>";
      slots.forEach((slot) => {
        const option = document.createElement("option");
        option.value = slot.id;
        option.textContent = `${slot.start} - ${slot.end}`;
        slotSelect.appendChild(option);
      });
    };

    serviceSelect.addEventListener("change", async () => {
      const serviceId = serviceSelect.value;
      if (!serviceId) {
        renderSlots([]);
        return;
      }

      const response = await fetch(`${endpoint}?serviceId=${serviceId}`);
      if (!response.ok) {
        renderSlots([]);
        return;
      }

      const slots = await response.json();
      renderSlots(slots);
    });
  });
};

const attachReservationHub = () => {
  if (!window.signalR) {
    return;
  }

  const liveTarget = document.querySelector("[data-live-reservations]");
  if (!liveTarget) {
    return;
  }

  const connection = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/reservations")
    .withAutomaticReconnect()
    .build();

  const showToast = (title, message) => {
    const container = document.getElementById("toast-container");
    if (!container || !window.bootstrap) {
      return;
    }

    const toast = document.createElement("div");
    toast.className = "toast";
    toast.setAttribute("role", "status");
    toast.setAttribute("aria-live", "polite");
    toast.setAttribute("aria-atomic", "true");
    toast.innerHTML = `
      <div class="toast-header">
        <strong class="me-auto">${title}</strong>
        <button type="button" class="btn-close" data-bs-dismiss="toast" aria-label="Close"></button>
      </div>
      <div class="toast-body">${message}</div>
    `;

    container.appendChild(toast);
    const toastInstance = new bootstrap.Toast(toast, { delay: 10000 });
    toastInstance.show();
    toast.addEventListener("hidden.bs.toast", () => toast.remove());
  };

  connection.on("ReservationUpdated", (payload) => {
    const service = payload?.service ?? "Service";
    const status = payload?.status ?? "updated";
    showToast("Reservation update", `Reservation for ${service} was ${status.toLowerCase()}.`);
    setTimeout(() => window.location.reload(), 800);
  });

  connection.start().catch(() => {});
};

document.addEventListener("DOMContentLoaded", () => {
  attachSlotPicker();
  attachReservationHub();
});
