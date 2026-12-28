export default defineEventHandler((event) => {
  const { pathname, search } = getRequestURL(event);
  const target = legacyTarget(pathname);
  if (target) {
    return sendRedirect(event, target + search, 301);
  }
});
