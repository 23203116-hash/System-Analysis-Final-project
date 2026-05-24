const AUTH_KEY = 'groceryInventory.auth'

export function isAuthenticated() {
  try {
    return localStorage.getItem(AUTH_KEY) === '1'
  } catch {
    return false
  }
}

export function signIn() {
  localStorage.setItem(AUTH_KEY, '1')
}

export function signOut() {
  localStorage.removeItem(AUTH_KEY)
}
