// Ask the connected native host to open its exact app build. If it cannot
// confirm success promptly, use the registered app link as a recovery path.
export async function openAppWithAck({send, waitForAck, fallback, timeoutMs = 1200}) {
  let timer;
  let cancelAck = () => {};
  let acknowledgement;
  try {
    const acknowledgementPromise = waitForAck(cancel => { cancelAck = cancel; });
    await send();
    acknowledgement = await Promise.race([
      new Promise(resolve => { timer = setTimeout(() => resolve(null), timeoutMs); }),
      acknowledgementPromise,
    ]);
  } catch {
    acknowledgement = null;
  } finally {
    clearTimeout(timer);
    cancelAck();
  }
  if (acknowledgement?.ok === true) return {ok: true, via: 'host'};
  await fallback();
  return {ok: true, via: 'link'};
}
