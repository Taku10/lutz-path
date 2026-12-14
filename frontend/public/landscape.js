export function drawLandscape(svg) {
  for (let i = 0; i < 23; i++) {
    const line = document.createElementNS('http://www.w3.org/2000/svg', 'path');
    line.setAttribute('d', `M0 ${125+i*3} Q100 ${45+i*6} 224 ${107+i*3} T480 ${47+i*5}`);
    svg.append(line);
  }
}
