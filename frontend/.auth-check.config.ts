import config from './playwright.config'; export default { ...config, workers: 2, use: { ...config.use, channel: 'msedge' }, projects: [{ name: 'edge', use: { channel: 'msedge' } }] };
