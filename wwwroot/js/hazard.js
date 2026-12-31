// The map
const washington = [[45.5, -124.9], [49.0, -116.9]];   // southwest corner, northeast corner
const map = L.map('mapBox', { zoomSnap: 0.25 }).fitBounds(washington);
map.zoomControl.setPosition('bottomleft');
L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
    maxZoom: 19,
    attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
}).addTo(map);

// The key box
const keyInput = document.getElementById('keyInput');
const keyButton = document.getElementById('keyButton');
const keyStatus = document.getElementById('keyStatus');

document.getElementById('keyForm').addEventListener('submit', async (event) => {
    event.preventDefault();   // stay on this page, do not reload
    const key = keyInput.value.trim();

    // Ask my C# app, with the key in a header
    const response = await fetch('/api/secret', {
        headers: { 'X-Access-Key': key }
    });

    if (response.ok) {
        sessionStorage.setItem('accessKey', key);   // remember it for this tab
        keyStatus.textContent = 'Key accepted.';
    } else {
        sessionStorage.removeItem('accessKey');
        keyStatus.textContent = 'Key not valid (' + response.status + ').';
    }
});

// The address box
const addressInput = document.getElementById('addressInput');
const addressButton = document.getElementById('addressButton');
const addressStatus = document.getElementById('addressStatus');

let pin = null;   // the pin on the map (none yet)

document.getElementById('addressForm').addEventListener('submit', async (event) => {
    event.preventDefault();   // stay on this page, do not reload
    const address = addressInput.value.trim();
    const key = sessionStorage.getItem('accessKey') || '';
    clearResults();
    askInput.value = '';   // empty the question box
    addressStatus.textContent = 'Searching...';

    // Ask my C# app. encodeURIComponent makes the address safe for a URL.
    const response = await fetch('/api/geocode?address=' + encodeURIComponent(address), {
        headers: { 'X-Access-Key': key }
    });

    if (response.status === 401) {
        addressStatus.textContent = 'Please check your access key first.';
        return;
    }

    const data = await response.json();

    if (!response.ok) {
        addressStatus.textContent = data.message;   // for example "Address not found."
        return;
    }
    showPlace(data);
});

// Removes the old results before a new search
function clearResults() {
    addressStatus.textContent = '';
    quakeStatus.textContent = '';
    landslideStatus.textContent = '';
    askAnswer.textContent = '';
    askStatus.textContent = '';
    document.getElementById('stepsBox').textContent = '';
    document.getElementById('stepsPanel').hidden = true;
    document.getElementById('quakeList').textContent = '';
    document.getElementById('landslideList').textContent = '';
    quakeLayer.clearLayers();
    landslideLayer.clearLayers();

    if (pin) {
        map.removeLayer(pin);
        pin = null;
    }

    // back to all of Washington
    map.fitBounds(washington, { animate: false });
}

// Shows one location: the pin, the zoom, the earthquakes and the landslides
function showPlace(place) {
    // Remove the old pin, then put a new one. Leaflet wants latitude first.
    if (pin) {
        map.removeLayer(pin);
    }

    const label = document.createElement('div');
    label.textContent = place.matchedAddress;   // plain text only, never HTML

    pin = L.marker([place.latitude, place.longitude]).addTo(map);
    pin.bindPopup(label);

    map.setView([place.latitude, place.longitude], 9);
    addressStatus.textContent = 'Found: ' + place.matchedAddress;
    showEarthquakes(place.latitude, place.longitude);
    showLandslides(place.latitude, place.longitude);
}

// The earthquake button

const quakeStatus = document.getElementById('quakeStatus');
const quakeLayer = L.layerGroup().addTo(map);

async function showEarthquakes(latitude, longitude) {
    const key = sessionStorage.getItem('accessKey') || '';
    quakeStatus.textContent = 'Searching ...';
    const response = await fetch('/api/earthquakes?latitude=' + latitude + '&longitude=' + longitude, {
        headers: { 'X-Access-Key': key }
    });
    if (response.status === 401) {
        quakeStatus.textContent = 'Please check your access key first.';
        return;
    }

    if (!response.ok) {
        const problem = await response.json();
        quakeStatus.textContent = problem.message;
        return;
    }

    const data = await response.json();
    quakeStatus.textContent = 'Earthquakes found: ' + data.count;
    quakeLayer.clearLayers();

    for (const quake of data.earthquakes) {
        const label = document.createElement('div');
        label.style.whiteSpace = 'pre-line';
        label.textContent = 'Earthquake\nMagnitude ' + quake.magnitude + ', ' + quake.place + '\n' + quake.time
            + '\nDepth: ' + quake.depthMiles + ' miles';

        // Remember the circle, so the list can find it later
        quake.circle = L.circleMarker([quake.latitude, quake.longitude], { radius: quake.magnitude * 4, color: '#17415c', fillOpacity: 0.55 }).addTo(quakeLayer).bindPopup(label);
    }

    // The 3 strongest earthquakes, as a clickable list
    const quakeList = document.getElementById('quakeList');
    quakeList.textContent = '';   // remove the old list

    const strongest = [...data.earthquakes].sort((a, b) => b.magnitude - a.magnitude).slice(0, 3);

    for (const quake of strongest) {
        const button = document.createElement('button');
        button.textContent = 'Magnitude ' + quake.magnitude + ', ' + quake.place;
        button.className = 'btn btn-sm btn-link text-dark text-start p-0';
        button.addEventListener('click', () => {
            quake.circle.openPopup();
            document.getElementById('mapBox').scrollIntoView({ behavior: 'smooth', block: 'nearest' });
        });

        const item = document.createElement('li');
        item.append(button);
        quakeList.append(item);
    }
}

const landslideStatus = document.getElementById('landslideStatus');
const landslideLayer = L.layerGroup().addTo(map);

async function showLandslides(latitude, longitude) {
    const key = sessionStorage.getItem('accessKey') || '';
    landslideStatus.textContent = 'Searching ...';
    const response = await fetch('/api/landslides?latitude=' + latitude + '&longitude=' + longitude, {
        headers: { 'X-Access-Key': key }
    });
    if (response.status === 401) {
        landslideStatus.textContent = 'Please check your access key first.';
        return;
    }

    if (!response.ok) {
        const problem = await response.json();
        landslideStatus.textContent = problem.message;
        return;
    }

    const data = await response.json();
    landslideStatus.textContent = 'Landslides reported within 20 miles: ' + data.count + ' (' + data.closeCount + ' of them within 5 miles)';
    if (data.count === 0) {
        landslideStatus.textContent = 'No landslides reported within 20 miles since late 2015. This does not mean it is safe.';
    }
    landslideLayer.clearLayers();

    for (const landslide of data.reports) {
        const label = document.createElement('div');
        label.style.whiteSpace = 'pre-line';
        label.textContent = 'Landslide\n' + (landslide.place || 'Place not named')
            + '\n' + landslide.date
            + '\nDamage: ' + (landslide.damage || 'not described')
            + '\nDistance: ' + landslide.distanceMiles + ' miles'
            + '\nReported by: ' + landslide.source;
        landslide.circle = L.circleMarker([landslide.latitude, landslide.longitude], { radius: 7, color: '#b0673f', fillOpacity: 0.55 }).addTo(landslideLayer).bindPopup(label);
    }
    // The 3 closest landslides, as a clickable list
    const landslideList = document.getElementById('landslideList');
    landslideList.textContent = '';   // remove the old list

    const closest = data.reports.slice(0, 3);

    for (const landslide of closest) {
        const button = document.createElement('button');
        button.textContent = (landslide.place || 'Place not named') + ', ' + landslide.distanceMiles + ' miles';
        button.className = 'btn btn-sm btn-link text-dark text-start p-0';
        button.addEventListener('click', () => {
            landslide.circle.openPopup();
            document.getElementById('mapBox').scrollIntoView({ behavior: 'smooth', block: 'nearest' });
        });

        const item = document.createElement('li');
        item.append(button);
        landslideList.append(item);
    }
}


// The question box
const askInput = document.getElementById('askInput');
const askButton = document.getElementById('askButton');
const askAnswer = document.getElementById('askAnswer');
const askStatus = document.getElementById('askStatus');
const askSpinner = document.getElementById('askSpinner');

// true = Claude is working, false = finished
function setBusy(busy) {
    askButton.disabled = busy;    // no second click while Claude is working
    askSpinner.hidden = !busy;
}
// Reads an answer line by line. Each line is one small JSON.
async function readLines(response, onLine) {
    const reader = response.body.pipeThrough(new TextDecoderStream()).getReader();
    let rest = '';   // a piece of a line that is not complete yet

    while (true) {
        const { value, done } = await reader.read();   // wait for the next piece
        if (done) break;

        rest += value;
        const lines = rest.split('\n');
        rest = lines.pop();   // the last piece may not be complete, keep it
        for (const line of lines) onLine(JSON.parse(line));
    }
    if (rest !== '') onLine(JSON.parse(rest));
}
// Adds one line to the steps box
function showStep(text) {
    // The name in the brackets gets its own color
    const end = text.indexOf(']') + 1;
    const who = document.createElement('span');
    who.textContent = text.slice(0, end);   // plain text, never HTML
    who.className = text.startsWith('[Claude]') ? 'from-claude' : 'from-app';

    const line = document.createElement('div');
    if (text.includes('sending Claude')) line.className = 'new-round';
    line.append(who, text.slice(end));

    const stepsBox = document.getElementById('stepsBox');
    stepsBox.appendChild(line);
    stepsBox.scrollTop = stepsBox.scrollHeight;   // always show the newest line
    document.getElementById('stepsPanel').hidden = false;
}
async function askClaude() {
    const key = sessionStorage.getItem('accessKey') || '';
    clearResults();
    addressInput.value = '';   // empty the address box
    askStatus.textContent = 'Thinking ...';

    const response = await fetch('/api/ask', {
        method: 'POST',
        headers: { 'X-Access-Key': key, 'Content-Type': 'application/json' },
        body: JSON.stringify({ question: askInput.value })
    });

    if (response.status === 401) {
        askStatus.textContent = 'Please check your access key first.';
        return;
    }

    let data = {};
    await readLines(response, (item) => {
        if (item.step)
            showStep(item.step);  // a step (soon: into the box)
        else
            data = item;                        // the last line: the answer
    });
    askStatus.textContent = '';   // Claude is finished
    if (data.message) {   // an error, also in the middle of the stream
        askStatus.textContent = data.message;
        return;
    }
    else
        askAnswer.textContent = data.answer;

    // Show where the facts come from
    if (data.sources.length > 0) {
        askAnswer.textContent += '\n\nSources:\n' + data.sources.join('\n');
    }
    // If Claude found a location, show it on the map
    if (data.place) {
        showPlace(data.place);
    } else if (data.approximatePlace) {
        showPlace(data.approximatePlace);
    }


}

// The button: turn the spinner on, ask, and always turn it off again

document.getElementById('askForm').addEventListener('submit', async (event) => {
    event.preventDefault();   // stay on this page, do not reload
    setBusy(true);
    try {
        await askClaude();
    } catch {
        askStatus.textContent = 'Something went wrong. Please try again.';
    } finally {
        setBusy(false);
    }
});

// The switches: show or hide one layer
document.getElementById('quakeSwitch').addEventListener('change', (event) => {
    if (event.target.checked) {
        quakeLayer.addTo(map);
    } else {
        quakeLayer.remove();
    }
});

document.getElementById('landslideSwitch').addEventListener('change', (event) => {
    if (event.target.checked) {
        landslideLayer.addTo(map);
    } else {
        landslideLayer.remove();
    }
});


// The menu: open one room, close the others
const rooms = ['home', 'map', 'site', 'about'];

function showRoom() {
    let name = location.hash.replace('#', '');   // '#map' becomes 'map'
    if (!rooms.includes(name)) name = 'home';    // the first visit has no '#'

    for (const room of rooms) {
        document.getElementById(room + 'Section').hidden = (room !== name);
        document.querySelector('.site-menu a[href="#' + room + '"]').classList.toggle('active', room === name);   // line under the open page
    }

    map.invalidateSize();    // the map measures its room again
    window.scrollTo(0, 0);   // start at the top
}

window.addEventListener('hashchange', showRoom);   // a click in the menu
showRoom();                                        // the first time
