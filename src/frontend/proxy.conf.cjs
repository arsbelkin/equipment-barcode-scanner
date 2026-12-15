module.exports = {
  '/api/**': {
    target: process.env.API_PROXY_TARGET || 'http://localhost:5275',
    secure: false,
    changeOrigin: true,
  },
};
