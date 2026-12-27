// Локальний перекладач: рушій Bergamot (Mozilla/Browsermt) з моделями Firefox Translations.
// Протокол: один JSON на рядок у stdin, одна відповідь на рядок у stdout.
//   {"id":1,"cmd":"load","pair":"en-uk","dir":"..."}
//   {"id":2,"cmd":"translate","pairs":["cs-en","en-uk"],"text":"..."}
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const readline = require('node:readline');

const FALLBACKS = {
  int8_prepare_a: 'int8PrepareAFallback',
  int8_prepare_b: 'int8PrepareBFallback',
  int8_prepare_b_from_transposed: 'int8PrepareBFromTransposedFallback',
  int8_prepare_b_from_quantized_transposed: 'int8PrepareBFromQuantizedTransposedFallback',
  int8_prepare_bias: 'int8PrepareBiasFallback',
  int8_multiply_and_add_bias: 'int8MultiplyAndAddBiasFallback',
  int8_select_columns_of_b: 'int8SelectColumnsOfBFallback',
};

const CONFIG = [
  'beam-size: 1', 'normalize: 1.0', 'word-penalty: 0', 'cpu-threads: 0',
  'gemm-precision: int8shiftAlphaAll', 'skip-cost: true', 'alignment: soft',
  'quiet: true', 'quiet-translation: true', 'max-length-break: 128',
  'mini-batch-words: 1024', 'workspace: 128', 'max-length-factor: 2.0', '',
].join('\n');

function start() {
  return new Promise((resolve, reject) => {
    const wasm = fs.readFileSync(path.join(__dirname, 'bergamot-translator-worker.wasm'));
    const Module = {
      print: (s) => process.stderr.write(s + '\n'),
      printErr: (s) => process.stderr.write(s + '\n'),
      instantiateWasm: (info, accept) => {
        const gemm = Object.fromEntries(Object.entries(FALLBACKS)
          .map(([k, name]) => [k, (...a) => Module.asm[name](...a)]));
        WebAssembly.instantiate(wasm, { ...info, wasm_gemm: gemm })
          .then(({ instance }) => accept(instance)).catch(reject);
        return {};
      },
      onRuntimeInitialized: () => resolve(Module),
    };
    global.Module = Module;
    global.require = require;
    global.__dirname = __dirname;
    global.__filename = __filename;
    const glue = path.join(__dirname, 'bergamot-translator-worker.js');
    vm.runInThisContext(fs.readFileSync(glue, 'utf8'), { filename: glue });
  });
}

(async () => {
  const M = await start();
  const service = new M.BlockingService({ cacheSize: 0 });
  const models = new Map();

  function memory(file, align) {
    const bytes = fs.readFileSync(file);
    const mem = new M.AlignedMemory(bytes.byteLength, align);
    mem.getByteArrayView().set(bytes);
    return mem;
  }

  function load(pair, dir) {
    if (models.has(pair)) return;
    const vocabs = new M.AlignedMemoryList();
    const model = memory(path.join(dir, 'model'), 256);
    const lex = memory(path.join(dir, 'lexicalShortlist'), 64);
    const src = path.join(dir, 'srcVocab');
    if (fs.existsSync(src)) {
      vocabs.push_back(memory(src, 64));
      vocabs.push_back(memory(path.join(dir, 'trgVocab'), 64));
    } else {
      vocabs.push_back(memory(path.join(dir, 'vocab'), 64));
    }
    models.set(pair, new M.TranslationModel(CONFIG, model, lex, vocabs, null));
  }

  function translate(pairs, text) {
    const input = new M.VectorString();
    const options = new M.VectorResponseOptions();
    input.push_back(text);
    options.push_back({ alignment: false, html: false, qualityScores: false });
    const chain = pairs.map((p) => {
      if (!models.has(p)) throw new Error('Модель не завантажено: ' + p);
      return models.get(p);
    });
    const out = chain.length > 1
      ? service.translateViaPivoting(chain[0], chain[1], input, options)
      : service.translate(chain[0], input, options);
    const result = out.get(0).getTranslatedText();
    input.delete(); options.delete(); out.delete();
    return result;
  }

  const send = (o) => process.stdout.write(JSON.stringify(o) + '\n');
  send({ id: 0, ok: true });
  readline.createInterface({ input: process.stdin }).on('line', (line) => {
    if (!line.trim()) return;
    let req = {};
    try {
      req = JSON.parse(line);
      if (req.cmd === 'load') { load(req.pair, req.dir); send({ id: req.id, ok: true }); }
      else send({ id: req.id, ok: true, text: translate(req.pairs, req.text) });
    } catch (e) {
      send({ id: req.id ?? -1, ok: false, error: String(e && e.message || e) });
    }
  }).on('close', () => process.exit(0));
})().catch((e) => { process.stderr.write(String(e && e.stack || e) + '\n'); process.exit(1); });
