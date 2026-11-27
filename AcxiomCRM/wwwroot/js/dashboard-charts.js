// Renders Chart.js charts on the AcxiomCRM Dashboard using server-authorized JSON data
document.addEventListener("DOMContentLoaded", function () {
    const dataEl = document.getElementById("dashboardChartData");
    if (!dataEl || typeof Chart === "undefined") return;

    const payload = JSON.parse(dataEl.textContent);

    const leadCanvas = document.getElementById("leadStatusChart");
    if (leadCanvas) {
        new Chart(leadCanvas, {
            type: "doughnut",
            data: {
                labels: payload.leadLabels,
                datasets: [{
                    data: payload.leadCounts,
                    backgroundColor: ["#0d6efd", "#0dcaf0", "#ffc107", "#dc3545", "#198754"],
                    borderWidth: 2,
                    borderColor: "#ffffff"
                }]
            },
            options: {
                responsive: true,
                cutout: "62%",
                plugins: { legend: { position: "bottom" } }
            }
        });
    }

    const pipelineCanvas = document.getElementById("pipelineChart");
    if (pipelineCanvas) {
        new Chart(pipelineCanvas, {
            type: "bar",
            data: {
                labels: payload.pipelineLabels,
                datasets: [{
                    label: "Amount",
                    data: payload.pipelineAmounts,
                    backgroundColor: ["#0dcaf0", "#0d6efd", "#ffc107", "#198754", "#dc3545"],
                    borderRadius: 6
                }]
            },
            options: {
                responsive: true,
                plugins: { legend: { display: false } },
                scales: { y: { beginAtZero: true } }
            }
        });
    }

    const salesCanvas = document.getElementById("monthlySalesChart");
    if (salesCanvas) {
        new Chart(salesCanvas, {
            type: "line",
            data: {
                labels: payload.monthlyLabels,
                datasets: [{
                    label: "Won Amount",
                    data: payload.monthlyTotals,
                    borderColor: "#198754",
                    backgroundColor: "rgba(25, 135, 84, 0.14)",
                    fill: true,
                    tension: 0.35,
                    pointRadius: 4,
                    pointBackgroundColor: "#198754"
                }]
            },
            options: {
                responsive: true,
                plugins: { legend: { display: false } },
                scales: { y: { beginAtZero: true } }
            }
        });
    }
});
