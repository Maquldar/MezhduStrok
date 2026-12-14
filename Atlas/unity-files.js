// Paths in a source checkout after running Setup.BuildWeb.
const playerDirectory = new URL('../Build/WebGL/Build/', document.baseURI)
window.atlasUnityFiles = {
  loader: new URL('WebGL.loader.js', playerDirectory).href,
  framework: new URL('WebGL.framework.js', playerDirectory).href,
  code: new URL('WebGL.wasm', playerDirectory).href,
  data: new URL('WebGL.data', playerDirectory).href
}
