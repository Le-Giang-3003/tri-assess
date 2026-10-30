import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const PORT = 3000;

const MIME_TYPES = {
  '.html': 'text/html; charset=UTF-8',
  '.css': 'text/css; charset=UTF-8',
  '.js': 'application/javascript; charset=UTF-8',
  '.json': 'application/json; charset=UTF-8',
  '.svg': 'image/svg+xml',
  '.png': 'image/png',
  '.jpg': 'image/jpeg',
  '.ico': 'image/x-icon',
};

const ROUTE_ALIASES = {
  '/': '/prototype/index.html',
  '': '/prototype/index.html',
  '/prototype': '/prototype/index.html',
  '/prototype/': '/prototype/index.html',
  '/hub': '/index.html',
  '/sinh-vien': '/triassess-scr03.html',
  '/gvhd': '/triassess-lecturer-scr03.html',
  '/hoi-dong': '/triassess-council-scr03.html',
  '/chu-nhiem-pm': '/triassess-admin-portal.html',
  '/quan-tri': '/triassess-sysadmin-portal.html',
};

const server = http.createServer((req, res) => {
  let reqPath = req.url.split('?')[0];
  if (ROUTE_ALIASES[reqPath]) {
    reqPath = ROUTE_ALIASES[reqPath];
  }

  let filePath = path.join(__dirname, reqPath);

  fs.stat(filePath, (err, stats) => {
    if (!err && stats.isDirectory()) {
      filePath = path.join(filePath, 'index.html');
      return fs.stat(filePath, (err2, stats2) => {
        if (err2 || !stats2.isFile()) {
          res.writeHead(404, { 'Content-Type': 'text/plain; charset=UTF-8' });
          res.end('404 Not Found');
          return;
        }
        serveFile(res, filePath);
      });
    }

    if (err || !stats.isFile()) {
      res.writeHead(404, { 'Content-Type': 'text/plain; charset=UTF-8' });
      res.end('404 Not Found');
      return;
    }

    serveFile(res, filePath);
  });
});

function serveFile(res, filePath) {
  const ext = path.extname(filePath).toLowerCase();
  const contentType = MIME_TYPES[ext] || 'application/octet-stream';

  res.writeHead(200, {
    'Content-Type': contentType,
    'Access-Control-Allow-Origin': '*',
    'Cache-Control': 'no-cache',
  });

  const stream = fs.createReadStream(filePath);
  stream.pipe(res);
}

server.listen(PORT, () => {
  console.log(`Server preview running at http://localhost:${PORT}/`);
  console.log(`Open http://localhost:${PORT}/ (TriAssess Hub)`);
});

