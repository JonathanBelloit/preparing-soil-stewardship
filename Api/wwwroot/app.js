const byId = id => document.getElementById(id);
const money = new Intl.NumberFormat("en-US", { style: "currency", currency: "USD" });
const form = document.querySelector("form");
const notice = byId("notice");

async function api(url, data) {
  const response = await fetch(url, data ? {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(data)
  } : {});
  const body = await response.json().catch(() => null);
  if (!response.ok) throw new Error(body?.error || "Check the request and try again.");
  return body;
}

function element(tag, text, className = "") {
  const node = document.createElement(tag);
  node.textContent = text;
  node.className = className;
  return node;
}

function renderRequest(item) {
  const article = element("article", "");
  const row = element("div", "", "row");
  row.append(element("span", item.purpose), element("strong", money.format(item.amount)));
  const actions = element("div", "", "actions");
  actions.append(element("span", item.status, "state " + item.status));
  if (item.status === "Pending") {
    for (const approve of [false, true]) {
      const button = element("button", approve ? "Approve" : "Decline", approve ? "" : "secondary");
      button.onclick = async () => {
        actions.querySelectorAll("button").forEach(b => b.disabled = true);
        try {
          const result = await api("/api/requests/" + item.id + "/decision", { approve });
          await refresh();
          notice.className = "";
          notice.textContent = result.status + " — " + result.purpose;
        } catch (error) {
          actions.querySelectorAll("button").forEach(b => b.disabled = false);
          showError(error);
        }
      };
      actions.append(button);
    }
  }
  article.append(row, actions);
  return article;
}

function showError(error) {
  notice.className = "problem";
  notice.textContent = error.message;
}

async function refresh() {
  const data = await api("/api/budget");
  for (const key of ["available", "reserved", "limit"]) {
    byId(key).textContent = money.format(data[key]);
  }
  byId("remaining").style.width = (100 * data.available / data.limit) + "%";
  byId("requests").replaceChildren(...data.requests.reverse().map(renderRequest));
}

form.onsubmit = async event => {
  event.preventDefault();
  const submit = form.querySelector("button");
  submit.disabled = true;
  byId("error").textContent = notice.textContent = "";
  try {
    await api("/api/requests", { purpose: byId("purpose").value, amount: byId("amount").value });
    form.reset();
    await refresh();
  } catch (error) {
    byId("error").textContent = error.message;
  } finally {
    submit.disabled = false;
  }
};
refresh().catch(showError);
