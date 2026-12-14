// Run after Setup.BuildWeb. The same Atlas directory is used for the desktop and portable builds.
const fs = require('node:fs')
const path = require('node:path')
const root = path.resolve(__dirname, '..')
const atlas = path.join(root, 'Atlas')
const player = path.join(root, 'Build', 'WebGL', 'Build')
const destination = path.join(root, 'Build', 'Integrated')
const htmlPath = path.join(root, 'Build', 'MezhduStrok.html')
const gameFiles = {
  loader: ['WebGL.loader.js', 'text/javascript'],
  framework: ['WebGL.framework.js', 'text/javascript'],
  data: ['WebGL.data', 'application/octet-stream'],
  code: ['WebGL.wasm', 'application/wasm']
}

function read(name) {
  return fs.readFileSync(path.join(atlas, name), 'utf8')
}
function inlineScript(source) {
  return '<script>\n' + source.replace(/<\/script/gi, '<\\/script') + '\n</script>'
}

function portableLoader() {
  // Keep WebAssembly out of the script parser and create Blob URLs only on opening a game.
  const blocks = []
  for (const [key, [name, mime]] of Object.entries(gameFiles)) {
    const encoded = fs.readFileSync(path.join(player, name)).toString('base64')
    blocks.push('<script type="application/octet-stream" data-resource="' + key +
      '" data-mime="' + mime + '">' + encoded + '</script>')
  }
  function attachPlayerFiles() {
    let urls
    Object.defineProperty(window, 'atlasUnityFiles', {
      get() {
        if (urls) return urls
        const files = {}
        for (const block of document.querySelectorAll('script[data-resource]')) {
          const chunks = []
          const encoded = block.textContent
          for (let start = 0; start < encoded.length; start += 262144) {
            const bin = atob(encoded.slice(start, start + 262144))
            const bytes = new Uint8Array(bin.length)
            for (let i = 0; i < bin.length; i++) bytes[i] = bin.charCodeAt(i)
            chunks.push(bytes)
          }
          files[block.dataset.resource] = URL.createObjectURL(new Blob(chunks, {type:block.dataset.mime}))
        }
        urls = files
        return urls
      }
    })
  }
  return blocks.join('\n') + inlineScript('(' + attachPlayerFiles.toString() + ')()')
}

function portableScript(name) {
  if (name === 'unity-files.js') return portableLoader()
  let source = read(name)
  if (name === 'assets.js') {
    source = source.replace(/"(Art|Sound)\/([^"]+)"/g, (_, dir, name) => {
      const mime = dir === 'Art' ? 'image/png' : 'audio/mpeg'
      const encoded = fs.readFileSync(path.join(atlas, dir, name)).toString('base64')
      return JSON.stringify('data:' + mime + ';base64,' + encoded)
    })
  }
  return inlineScript(source)
}

for (const [filename] of Object.values(gameFiles)) {
  if (!fs.existsSync(path.join(player, filename))) throw Error('Missing build file: ' + filename)
}
const html = read('index.html')
  .replace(/<link rel="stylesheet" href="([^"]+)">/g, (_, name) => '<style>' + read(name) + '</style>')
  .replace(/<script src="([^"]+)"><\/script>/g, (_, name) => portableScript(name))
fs.writeFileSync(htmlPath + '.partial', html)
fs.renameSync(htmlPath + '.partial', htmlPath)
const content = path.join(destination,'Content')
fs.cpSync(atlas,path.join(content,'Atlas'),{recursive:true})
const output = path.join(content, 'Build', 'WebGL', 'Build')
fs.mkdirSync(output, {recursive:true})
for (const [filename] of Object.values(gameFiles)) {
  fs.copyFileSync(path.join(player, filename), path.join(output, filename))
}
console.log('Portable HTML:', htmlPath, fs.statSync(htmlPath).size)
console.log('Desktop:', destination)
