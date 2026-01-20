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

  const pendingCount = document.getElementById("pending-count");
  if (!pendingCount) {
    return;
  }

  const connection = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/reservations")
    .withAutomaticReconnect()
    .build();

  connection.on("ReservationUpdated", () => {
    window.location.reload();
  });

  connection.start().catch(() => {});
};

document.addEventListener("DOMContentLoaded", () => {
  attachSlotPicker();
  attachReservationHub();
});
