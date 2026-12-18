/**
 * jsdom has no HTMLDialogElement.showModal or close. These do what the site relies on: showModal and close set and
 * clear `open`, and Escape on an open modal dialog sends it a cancelable `cancel` event, closing it unless the
 * event is cancelled, as a browser does.
 */
export function installFakeDialog() {
  const prototype = HTMLDialogElement.prototype
  prototype.showModal = function showModal(this: HTMLDialogElement) {
    if (this.open) return
    this.setAttribute('open', '')
    modalDialogs.push(this)
    focusFirstControlIn(this)
  }
  prototype.close = function close(this: HTMLDialogElement) {
    if (!this.open) return
    this.removeAttribute('open')
    modalDialogs.splice(modalDialogs.indexOf(this), 1)
    this.dispatchEvent(new Event('close'))
  }

  document.addEventListener('keydown', event => {
    if (event.key !== 'Escape') return
    const topDialog = modalDialogs.findLast(dialog => dialog.open && dialog.isConnected)
    if (!topDialog) return
    const cancel = new Event('cancel', { cancelable: true })
    if (topDialog.dispatchEvent(cancel)) topDialog.close()
  })
}

const modalDialogs: HTMLDialogElement[] = []

/**
 * A browser's showModal focuses the dialog's `autofocus` element, or else its first focusable control. React never
 * writes `autoFocus` to the DOM, and its own focus() runs while the dialog is still closed, so in a browser the first
 * control is what gets the focus.
 */
function focusFirstControlIn(dialog: HTMLDialogElement) {
  const control = dialog.querySelector<HTMLElement>(
    '[autofocus], button:not(:disabled), input:not(:disabled), select:not(:disabled), textarea:not(:disabled), a[href]',
  )
  control?.focus()
}
