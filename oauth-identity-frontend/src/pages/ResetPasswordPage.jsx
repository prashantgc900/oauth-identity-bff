import { useEffect, useState } from "react";
import { Link, useSearchParams } from "react-router";
import { resetPasswordApi } from "../api/authApi";
import "../styles/card.css";
import "../styles/form.css";
import "../styles/feedback.css";

export default function ResetPasswordPage() {
  const [password, setPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [isLoading, setIsLoading] = useState(false);
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");
  const [searchParams] = useSearchParams();

  const userId = searchParams.get("userId") ?? "";
  const token = searchParams.get("token") ?? "";

  const handleResetPassword = async (e) => {
    e.preventDefault();
    setIsLoading(true);
    setMessage("");
    setError("");

    try {
      const response = await resetPasswordApi(userId, token, password);
      setMessage(response.message);
    } catch (error) {
      console.error(error);
      setError(error.response?.data?.detail ?? "Resetting password failed");
    } finally {
      setIsLoading(false);
    }
  };

  useEffect(() => {
    if (!userId || !token) {
      setError("Reset password link is invalid.");
    }
  }, [userId, token]);

  return (
    <main className="auth-card">
      <h1>Reset Password</h1>
      {userId && token && (
        <form className="auth-form" onSubmit={handleResetPassword}>
          <div className="field">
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
          <div className="field">
            <label htmlFor="confirmPassword">Confirm Password</label>
            <input
              id="confirmPassword"
              type="password"
              placeholder="Confirm Password"
              required
              value={confirmPassword}
              onChange={(e) => setConfirmPassword(e.target.value)}
            />
          </div>
          <button
            className="btn btn-primary"
            type="submit"
            disabled={!password || password !== confirmPassword || isLoading}
          >
            {isLoading ? "Resetting Password..." : "Reset Password"}
          </button>
        </form>
      )}
      {error && (
        <p className="alert" role="alert">
          {error}
        </p>
      )}
      {message && (
        <p className="status" role="status">
          {message}
        </p>
      )}
      <Link to={"/login"}>Back To Login</Link>
    </main>
  );
}
