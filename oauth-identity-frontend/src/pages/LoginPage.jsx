import { useState } from "react";
import { useAuth } from "../context/AuthContext";
import { Link, useNavigate } from "react-router";

export default function LoginPage() {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const { login } = useAuth();
  const navigate = useNavigate();
  const [isLoggingIn, setIsLoggingIn] = useState(false);
  const [error, setError] = useState("");

  const handleLogin = async (e) => {
    e.preventDefault();
    setIsLoggingIn(true);
    setError("");

    try {
      const loginResponse = await login(email, password);
      navigate("/dashboard");
    } catch (error) {
      console.error(error);
      setError(error.response?.data?.detail ?? "Login failed");
    } finally {
      setIsLoggingIn(false);
    }
  };

  const handleLoginWithGoogle = () => {
    window.location.assign("/api/auth/login/google");
  };

  const handleLoginWithMicrosoft = () => {
    window.location.assign("/api/auth/login/microsoft");
  };

  return (
    <main>
      <h1>Login Page</h1>
      <form onSubmit={handleLogin}>
        <div>
          <label htmlFor="email">Email</label>
          <input
            id="email"
            type="email"
            placeholder="Email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            required
          />
        </div>
        <div>
          <label htmlFor="password">Password</label>
          <input
            id="password"
            type="password"
            placeholder="Password"
            required
            value={password}
            onChange={(e) => setPassword(e.target.value)}
          />
        </div>
        <button type="submit" disabled={isLoggingIn}>
          {isLoggingIn ? "Logging In..." : "Log In"}
        </button>
      </form>
      <div>
        <button type="button" onClick={handleLoginWithGoogle}>
          Sign In With Google
        </button>
        <button type="button" onClick={handleLoginWithMicrosoft}>
          Sign In With Microsoft
        </button>
      </div>
      <div>
        <Link to={"/register"}>Register User</Link>
      </div>
      {error && <p role="alert">{error}</p>}
    </main>
  );
}
