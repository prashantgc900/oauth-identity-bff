import { createContext, use, useContext, useEffect, useState } from "react";
import { getCurrentUser, loginApi, logoutApi } from "../api/authApi";

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null);
  const [isLoading, setIsLoading] = useState(true);

  const logout = async () => {
    await logoutApi();
    setUser(null);
  };

  const login = async (email, password) => {
    await loginApi(email, password);
    const user = await getCurrentUser();
    setUser(user);
  };

  useEffect(() => {
    const restoreSession = async () => {
      try {
        const user = await getCurrentUser();
        setUser(user);
      } catch (error) {
        if (error.response?.status !== 401) {
          console.error("Session restoration failed:", error);
        }

        setUser(null);
      } finally {
        setIsLoading(false);
      }
    };

    restoreSession();
  }, []);

  return (
    <AuthContext.Provider
      value={{
        user,
        login,
        logout,
        isAuthenticated: Boolean(user),
        isLoading,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const context = useContext(AuthContext);

  if (!context) {
    throw new Error("useAuth must be used within AuthProvider");
  }

  return context;
}
