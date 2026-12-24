import { useState } from "react";
import { forgotPasswordApi } from "../api/authApi";
import { Link } from "react-router";
import "../styles/card.css";
import "../styles/form.css";
import "../styles/feedback.css";

export default function ForgotPassword() {
  const [email, setEmail] = useState("");
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");

  const handleForgotPassword = async (e) => {
    e.preventDefault();
    setIsLoading(true);
    setError("");
    setMessage("");

    try {
      const response = await forgotPasswordApi(email);
      setMessage(response.message);
    } catch (error) {
      console.error(error);
      setError(
        error.response?.data?.detail ?? "Error in requesting password change",
      );
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <main className="auth-card">
      <h1>Forgot Password</h1>
      <form className="auth-form" onSubmit={handleForgotPassword}>
        <div className="field">
          <label htmlFor="email">Email</label>
          <input
            id="email"
            type="email"
            placeholder="Email"
            required
            value={email}
            onChange={(e) => setEmail(e.target.value)}
          />
        </div>
        <button className="btn btn-primary" type="submit" disabled={isLoading}>
          {isLoading ? "Sending Reset Link..." : "Forgot Password"}
        </button>
      </form>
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
