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

  const updateUserView = (payload) => {
    const row = document.querySelector(`[data-reservation-id='${payload?.id}']`);
    if (!row) {
      return;
    }

    const statusText = (payload?.status ?? "Updated").toString();
    const pill = row.querySelector(".status-pill");
    if (pill) {
      pill.textContent = statusText;
      pill.classList.remove("status-pending", "status-approved", "status-cancelled");
      pill.classList.add(`status-${statusText.toLowerCase()}`);
    }

    if (statusText.toLowerCase() !== "pending") {
      const actions = row.querySelector(".reservation-actions");
      if (actions) {
        actions.innerHTML = "";
      }
    }
  };

  const updateAdminView = (payload) => {
    const row = document.querySelector(`[data-reservation-id='${payload?.id}']`);
    if (!row) {
      return;
    }

    const statusText = (payload?.status ?? "Updated").toString();
    if (statusText.toLowerCase() !== "pending") {
      row.remove();

      const pendingCount = document.getElementById("pending-count");
      if (pendingCount) {
        const current = Number.parseInt(pendingCount.textContent ?? "0", 10);
        pendingCount.textContent = Math.max(0, current - 1).toString();
      }

      if (statusText.toLowerCase() === "approved") {
        const approvedCount = document.getElementById("approved-count");
        if (approvedCount) {
          const current = Number.parseInt(approvedCount.textContent ?? "0", 10);
          approvedCount.textContent = (current + 1).toString();
        }
      }
    }
  };

  connection.on("ReservationUpdated", (payload) => {
    const mode = liveTarget.dataset.liveReservations;
    if (mode === "admin") {
      updateAdminView(payload);
    }
    if (mode === "user") {
      updateUserView(payload);
    }

    window.location.reload();
  });

  connection.start().catch(() => {});
};

document.addEventListener("DOMContentLoaded", () => {
  attachSlotPicker();
  attachReservationHub();
});
